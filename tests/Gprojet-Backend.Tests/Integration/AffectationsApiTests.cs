using System.Collections.Concurrent;
using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Gprojet.Backend.Common.Evenements;
using Gprojet.Backend.Contracts.Organisation;
using Gprojet.Backend.Contracts.Projets;
using Gprojet.Backend.Services.Projets.Evenements;
using Gprojet.Backend.Infrastructure.Authentification;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Gprojet.Backend.Tests.Integration;

/// <summary>
/// Affectation en cascade sur pg-test (P5-T03, H-073/H-074). D1 (dir) → V1 (chefV) → S1 (chefS, simple), S2 (chefS2) ;
/// D1 → V2 (chefV2) → S3 (chefS3). chefV délègue V1 à delegV (droit d'affecter) et à delegVSans (création seulement).
/// Les projets sont créés par le directeur : EN_AFFECTATION, chemin D1, sans entité porteuse.
/// </summary>
[Collection(PgTestGroupe.Nom)]
[Trait("Category", "Integration")]
public sealed class AffectationsApiTests(PgTestFixture pg) : IAsyncLifetime
{
    private static readonly DateOnly Aujourdhui = DateOnly.FromDateTime(DateTime.UtcNow);
    private readonly string _sfx = Guid.NewGuid().ToString("N")[..8];
    private readonly Dictionary<string, Guid> _ids = [];
    private readonly Enregistreur _evenements = new();
    private Guid _dev;

    private Guid Id(string cle) => _ids[cle];

    private string Mat(string agent) => agent + _sfx;

    private string Chemin(params string[] cles) => string.Join('.', cles.Select(c => Id(c).ToString("N")));

    public async Task InitializeAsync()
    {
        string[] agents = ["dir", "chefV", "chefV2", "chefS", "chefS2", "chefS3", "simple", "delegV", "delegVSans"];
        foreach (var k in agents.Concat(["D1", "V1", "V2", "S1", "S2", "S3"]))
        {
            _ids[k] = Guid.CreateVersion7();
        }

        var entites = new (string Cle, string Niveau, string? Parent, string Chemin, string Chef)[]
        {
            ("D1", "DIRECTION", null, Chemin("D1"), "dir"),
            ("V1", "DIVISION", "D1", Chemin("D1", "V1"), "chefV"),
            ("V2", "DIVISION", "D1", Chemin("D1", "V2"), "chefV2"),
            ("S1", "SERVICE", "V1", Chemin("D1", "V1", "S1"), "chefS"),
            ("S2", "SERVICE", "V1", Chemin("D1", "V1", "S2"), "chefS2"),
            ("S3", "SERVICE", "V2", Chemin("D1", "V2", "S3"), "chefS3"),
        };
        var sql = string.Concat(entites.Select(e =>
            $"INSERT INTO org.entite_organisationnelle (id, code, libelle, niveau, parent_id, chemin) VALUES ('{Id(e.Cle)}', '{e.Cle}{_sfx}', 'E {e.Cle}', '{e.Niveau}', {(e.Parent is null ? "NULL" : $"'{Id(e.Parent)}'")}, '{e.Chemin}');\n"));
        var rattachement = entites.ToDictionary(e => e.Chef, e => e.Cle);
        rattachement["simple"] = "S1";
        rattachement["delegV"] = "S1";
        rattachement["delegVSans"] = "S2";
        sql += string.Concat(agents.Select(a =>
            $"INSERT INTO org.agent (id, matricule, nom, prenom, email, entite_id) VALUES ('{Id(a)}', '{Mat(a)}', 'Nom{a}', 'Prenom', '{a}{_sfx}@x.ma', '{Id(rattachement[a])}');\n" +
            $"INSERT INTO org.rattachement (agent_id, entite_id, date_debut) VALUES ('{Id(a)}', '{Id(rattachement[a])}', '{Aujourdhui.AddDays(-30):yyyy-MM-dd}');\n"));
        sql += string.Concat(entites.Select(e => $"UPDATE org.entite_organisationnelle SET responsable_id = '{Id(e.Chef)}' WHERE id = '{Id(e.Cle)}';\n"));
        var debut = Aujourdhui.AddDays(-2).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var fin = Aujourdhui.AddDays(10).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        sql += $"""
            INSERT INTO org.delegation (delegant_id, delegataire_id, entite_id, date_debut, date_fin, peut_creer_projet, peut_affecter) VALUES
              ('{Id("chefV")}', '{Id("delegV")}', '{Id("V1")}', '{debut}', '{fin}', false, true),
              ('{Id("chefV")}', '{Id("delegVSans")}', '{Id("V1")}', '{debut}', '{fin}', true, false);
            """;
        await Executer(sql);
        _dev = Guid.Parse((await ScalarAsync("SELECT id FROM projet.type_projet WHERE code = 'DEV' AND NOT est_supprime"))!);
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private async Task Executer(string sql)
    {
        await using var c = pg.Ouvrir();
        await c.OpenAsync();
        await new NpgsqlCommand(sql, c).ExecuteNonQueryAsync();
    }

    private async Task<string?> ScalarAsync(string sql)
    {
        await using var c = pg.Ouvrir();
        await c.OpenAsync();
        return (await new NpgsqlCommand(sql, c).ExecuteScalarAsync())?.ToString();
    }

    private WebApplicationFactory<Program> Fabrique()
    {
        _evenements.Chaine = pg.Chaine;
        return new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
        {
            b.UseEnvironment("Development");
            b.UseSetting("ConnectionStrings:Gp", pg.Chaine);
            b.ConfigureServices(s => s.AddSingleton<IGestionnaireEvenement>(_evenements));
        });
    }

    private HttpClient Client(WebApplicationFactory<Program> f, string agent)
    {
        var c = f.CreateClient();
        c.DefaultRequestHeaders.Add(DevAuthHandler.EnTete, Mat(agent));
        return c;
    }

    private static string Url(Guid projet, Guid? affectation = null, string? action = null) =>
        $"/api/projets/{projet}/affectations" + (affectation is null ? "" : $"/{affectation}/{action}");

    private async Task<Guid> ProjetDuDirecteurAsync(WebApplicationFactory<Program> f)
    {
        var r = await Client(f, "dir").PostAsJsonAsync("/api/projets", new CreerProjetDto("Projet affecté", _dev));
        r.StatusCode.Should().Be(HttpStatusCode.Created, await r.Content.ReadAsStringAsync());
        return (await r.Content.ReadFromJsonAsync<ProjetDto>())!.Id;
    }

    private static async Task<AffectationDto> LireAsync(HttpResponseMessage r, HttpStatusCode attendu)
    {
        r.StatusCode.Should().Be(attendu, await r.Content.ReadAsStringAsync());
        return (await r.Content.ReadFromJsonAsync<AffectationDto>())!;
    }

    private async Task<AffectationDto> AffecterAsync(WebApplicationFactory<Program> f, string agent, Guid projet, string cible) =>
        await LireAsync(await Client(f, agent).PostAsJsonAsync(Url(projet), new AffecterProjetDto(Id(cible))), HttpStatusCode.Created);

    private async Task<AffectationDto> AccepterAsync(WebApplicationFactory<Program> f, string agent, Guid projet, Guid affectation) =>
        await LireAsync(await Client(f, agent).PostAsync(Url(projet, affectation, "acceptation"), null), HttpStatusCode.OK);

    private async Task<ProjetDto> ProjetAsync(WebApplicationFactory<Program> f, string agent, Guid projet) =>
        (await Client(f, agent).GetFromJsonAsync<ProjetDto>($"/api/projets/{projet}"))!;

    private async Task<string?> CheminProjetAsync(Guid projet) =>
        await ScalarAsync($"SELECT chemin_entite::text FROM projet.projet WHERE id = '{projet}'");

    private async Task<string?> ActivesAsync(Guid projet) =>
        await ScalarAsync($"SELECT count(*) FROM projet.affectation_projet WHERE projet_id = '{projet}' AND est_active");

    private async Task<FileAffectationDto> FileAsync(WebApplicationFactory<Program> f, string agent) =>
        (await Client(f, agent).GetFromJsonAsync<FileAffectationDto>("/api/projets/a-affecter"))!;

    [Fact]
    public async Task File_d_affectation_chaque_chef_voit_sa_file_et_rien_hors_de_son_perimetre()
    {
        await using var f = Fabrique();
        var p = await ProjetDuDirecteurAsync(f);
        static IEnumerable<Guid> Ids(IEnumerable<ProjetAAffecterDto> l) => l.Select(x => x.Projet.Id);

        var file = await FileAsync(f, "dir");
        Ids(file.AAffecter).Should().Contain(p);
        file.AAccepter.Should().BeEmpty();
        foreach (var sans in new[] { "chefV", "chefV2", "chefS", "simple", "delegVSans" })
        {
            var autre = await FileAsync(f, sans);
            Ids(autre.AAffecter.Concat(autre.AAccepter)).Should().NotContain(p, sans);
        }

        var aff = await AffecterAsync(f, "dir", p, "V1");
        file = await FileAsync(f, "dir");
        Ids(file.AAffecter.Concat(file.AAccepter)).Should().NotContain(p, "affectation en attente : plus à affecter");
        foreach (var avecDroit in new[] { "chefV", "delegV" })
        {
            file = await FileAsync(f, avecDroit);
            var a = file.AAccepter.Single(x => x.Projet.Id == p);
            a.Affectation!.Id.Should().Be(aff.Id);
            a.Affectation.EntiteCibleLibelle.Should().Be("E V1");
            Ids(file.AAffecter).Should().NotContain(p, avecDroit);
        }

        foreach (var sans in new[] { "chefV2", "chefS", "delegVSans" })
        {
            var autre = await FileAsync(f, sans);
            Ids(autre.AAffecter.Concat(autre.AAccepter)).Should().NotContain(p, sans);
        }

        await AccepterAsync(f, "chefV", p, aff.Id);
        file = await FileAsync(f, "chefV");
        Ids(file.AAffecter).Should().Contain(p);
        Ids(file.AAccepter).Should().NotContain(p);
        Ids((await FileAsync(f, "dir")).AAffecter).Should().NotContain(p);
    }

    [Fact]
    public async Task Scenario_complet_directeur_division_service_le_chemin_final_est_celui_du_service()
    {
        await using var f = Fabrique();
        var p = await ProjetDuDirecteurAsync(f);

        var versDivision = await AffecterAsync(f, "dir", p, "V1");
        versDivision.Statut.Should().Be(StatutDAffectation.EnAttente);
        versDivision.EstActive.Should().BeTrue();
        versDivision.PrecedenteId.Should().BeNull();
        versDivision.NiveauCible.Should().Be(NiveauOrganigramme.Division);
        versDivision.EntiteSourceId.Should().Be(Id("D1"));
        versDivision.EntiteCibleLibelle.Should().Be("E V1");
        versDivision.AffecteParId.Should().Be(Id("dir"));
        (await CheminProjetAsync(p)).Should().Be(Chemin("D1")); // tant que la cible n'a pas accepté, le projet reste à la source

        // Le chef de la cible voit le projet qu'on lui propose ; pas ses services.
        (await Client(f, "chefV").GetAsync($"/api/projets/{p}")).StatusCode.Should().Be(HttpStatusCode.OK);
        (await Client(f, "chefS").GetAsync($"/api/projets/{p}")).StatusCode.Should().Be(HttpStatusCode.NotFound);

        var accepteeDivision = await AccepterAsync(f, "chefV", p, versDivision.Id);
        accepteeDivision.Statut.Should().Be(StatutDAffectation.Acceptee);
        accepteeDivision.ReponduParId.Should().Be(Id("chefV"));
        accepteeDivision.DateReponse.Should().NotBeNull();
        var projet = await ProjetAsync(f, "chefV", p);
        projet.EntitePorteuseId.Should().Be(Id("V1"));
        projet.Statut.Should().Be(StatutDeProjet.EnAffectation);
        (await CheminProjetAsync(p)).Should().Be(Chemin("D1", "V1"));

        var versService = await AffecterAsync(f, "chefV", p, "S1");
        versService.PrecedenteId.Should().Be(versDivision.Id);
        versService.EntiteSourceId.Should().Be(Id("V1"));
        versService.NiveauCible.Should().Be(NiveauOrganigramme.Service);
        await AccepterAsync(f, "chefS", p, versService.Id);

        projet = await ProjetAsync(f, "chefS", p);
        projet.EntitePorteuseId.Should().Be(Id("S1"));
        projet.EntiteCreatriceId.Should().Be(Id("D1"));
        projet.Statut.Should().Be(StatutDeProjet.EnCours);
        (await CheminProjetAsync(p)).Should().Be(Chemin("D1", "V1", "S1"));
        (await Client(f, "dir").GetAsync($"/api/projets/{p}")).StatusCode.Should().Be(HttpStatusCode.OK);
        (await Client(f, "chefV").GetAsync($"/api/projets/{p}")).StatusCode.Should().Be(HttpStatusCode.OK);
        (await Client(f, "chefV2").GetAsync($"/api/projets/{p}")).StatusCode.Should().Be(HttpStatusCode.NotFound);

        // Chaîne lisible par toute la hiérarchie, une seule affectation active (la plus récente).
        var chaine = (await Client(f, "dir").GetFromJsonAsync<List<AffectationDto>>(Url(p)))!;
        chaine.Select(a => a.Id).Should().Equal(versDivision.Id, versService.Id);
        chaine.Select(a => a.EstActive).Should().Equal(false, true);
        chaine.Should().AllSatisfy(a => a.Statut.Should().Be(StatutDAffectation.Acceptee));
        (await ActivesAsync(p)).Should().Be("1");
        (await Client(f, "chefV2").GetAsync(Url(p))).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await ScalarAsync($"SELECT count(*) FROM commun.historique WHERE type_cible = 'affectation_projet' AND cible_id IN ('{versDivision.Id}', '{versService.Id}') AND action = 'CREATION'")).Should().Be("2");

        // Événements publiés après chaque commit, dans l'ordre.
        _evenements.Pour(p).Should().Equal(
            new ProjetAffecte(p, versDivision.Id, Id("D1"), Id("V1"), Id("dir")),
            new AffectationAcceptee(p, versDivision.Id, Id("D1"), Id("V1"), Id("chefV")),
            new ProjetAffecte(p, versService.Id, Id("V1"), Id("S1"), Id("chefV")),
            new AffectationAcceptee(p, versService.Id, Id("V1"), Id("S1"), Id("chefS")));
        _evenements.VusCommites(p).Should().BeTrue();
    }

    [Fact]
    public async Task Renvoi_avec_motif_obligatoire_le_projet_revient_a_l_emetteur_et_la_precedente_redevient_active()
    {
        await using var f = Fabrique();
        var p = await ProjetDuDirecteurAsync(f);
        var versDivision = await AffecterAsync(f, "dir", p, "V1");
        await AccepterAsync(f, "chefV", p, versDivision.Id);
        var versService = await AffecterAsync(f, "chefV", p, "S1");

        var chefS = Client(f, "chefS");
        (await chefS.PostAsJsonAsync(Url(p, versService.Id, "renvoi"), new RenvoyerAffectationDto(""))).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await chefS.PostAsJsonAsync(Url(p, versService.Id, "renvoi"), new RenvoyerAffectationDto("   "))).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var renvoyee = await LireAsync(await chefS.PostAsJsonAsync(Url(p, versService.Id, "renvoi"), new RenvoyerAffectationDto("Pas de ressource ce trimestre")), HttpStatusCode.OK);

        renvoyee.Statut.Should().Be(StatutDAffectation.Renvoyee);
        renvoyee.MotifReponse.Should().Be("Pas de ressource ce trimestre");
        renvoyee.EstActive.Should().BeFalse();
        var projet = await ProjetAsync(f, "chefV", p);
        projet.EntitePorteuseId.Should().Be(Id("V1"));
        projet.Statut.Should().Be(StatutDeProjet.EnAffectation);
        (await CheminProjetAsync(p)).Should().Be(Chemin("D1", "V1"));
        (await chefS.GetAsync($"/api/projets/{p}")).StatusCode.Should().Be(HttpStatusCode.NotFound); // le service ne voit plus le projet renvoyé
        (await ScalarAsync($"SELECT est_active FROM projet.affectation_projet WHERE id = '{versDivision.Id}'")).Should().Be("True");
        (await ActivesAsync(p)).Should().Be("1");
        _evenements.Pour(p).Last().Should().Be(new AffectationRenvoyee(p, versService.Id, Id("V1"), Id("S1"), Id("chefS"), "Pas de ressource ce trimestre"));

        // La division peut alors réaffecter ailleurs : la chaîne repart de l'acceptation de la division.
        (await AffecterAsync(f, "chefV", p, "S2")).PrecedenteId.Should().Be(versDivision.Id);
    }

    [Fact]
    public async Task Renvoi_au_premier_niveau_le_projet_revient_a_l_entite_creatrice_sans_porteuse()
    {
        await using var f = Fabrique();
        var p = await ProjetDuDirecteurAsync(f);
        var versDivision = await AffecterAsync(f, "dir", p, "V2");
        await LireAsync(await Client(f, "chefV2").PostAsJsonAsync(Url(p, versDivision.Id, "renvoi"), new RenvoyerAffectationDto("Hors compétence")), HttpStatusCode.OK);

        var projet = await ProjetAsync(f, "dir", p);
        projet.EntitePorteuseId.Should().BeNull();
        projet.Statut.Should().Be(StatutDeProjet.EnAffectation);
        (await CheminProjetAsync(p)).Should().Be(Chemin("D1"));
        (await ActivesAsync(p)).Should().Be("0");
        (await Client(f, "chefV2").GetAsync($"/api/projets/{p}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Annulation_par_l_emetteur_seulement_d_une_affectation_en_attente()
    {
        await using var f = Fabrique();
        var p = await ProjetDuDirecteurAsync(f);
        var versDivision = await AffecterAsync(f, "dir", p, "V1");

        (await Client(f, "chefV").PostAsync(Url(p, versDivision.Id, "annulation"), null)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        var annulee = await LireAsync(await Client(f, "dir").PostAsync(Url(p, versDivision.Id, "annulation"), null), HttpStatusCode.OK);
        annulee.Statut.Should().Be(StatutDAffectation.Annulee);
        annulee.EstActive.Should().BeFalse();
        (await ActivesAsync(p)).Should().Be("0");
        (await CheminProjetAsync(p)).Should().Be(Chemin("D1"));
        (await ProjetAsync(f, "dir", p)).EntitePorteuseId.Should().BeNull();
        _evenements.Pour(p).Last().Should().Be(new AffectationAnnulee(p, versDivision.Id, Id("D1"), Id("V1"), Id("dir")));

        (await Client(f, "dir").PostAsync(Url(p, versDivision.Id, "annulation"), null)).StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await Client(f, "chefV").PostAsync(Url(p, versDivision.Id, "acceptation"), null)).StatusCode.Should().Be(HttpStatusCode.NotFound); // plus visible

        // Une affectation acceptée ne s'annule pas (on la réaffecte).
        var nouvelle = await AffecterAsync(f, "dir", p, "V1");
        await AccepterAsync(f, "chefV", p, nouvelle.Id);
        (await Client(f, "dir").PostAsync(Url(p, nouvelle.Id, "annulation"), null)).StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Reaffectation_avec_motif_vers_une_autre_sous_entite_de_la_meme_source()
    {
        await using var f = Fabrique();
        var p = await ProjetDuDirecteurAsync(f);
        var dir = Client(f, "dir");
        var versV1 = await AffecterAsync(f, "dir", p, "V1");

        (await dir.PostAsJsonAsync(Url(p, versV1.Id, "reaffectation"), new ReaffecterProjetDto(Id("V2"), ""))).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await dir.PostAsJsonAsync(Url(p, versV1.Id, "reaffectation"), new ReaffecterProjetDto(Id("V1"), "Même"))).StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await dir.PostAsJsonAsync(Url(p, versV1.Id, "reaffectation"), new ReaffecterProjetDto(Id("S1"), "Saut"))).StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await Client(f, "chefV").PostAsJsonAsync(Url(p, versV1.Id, "reaffectation"), new ReaffecterProjetDto(Id("V2"), "Pas moi"))).StatusCode.Should().Be(HttpStatusCode.Forbidden);

        var versV2 = await LireAsync(await dir.PostAsJsonAsync(Url(p, versV1.Id, "reaffectation"), new ReaffecterProjetDto(Id("V2"), "Plan de charge", "Urgent")), HttpStatusCode.Created);
        versV2.Statut.Should().Be(StatutDAffectation.EnAttente);
        versV2.EntiteCibleId.Should().Be(Id("V2"));
        versV2.EntiteSourceId.Should().Be(Id("D1"));
        versV2.Instructions.Should().Be("Urgent");
        versV2.PrecedenteId.Should().BeNull(); // chaîne : l'acceptée qui a amené le projet à la source (aucune ici)
        (await ScalarAsync($"SELECT statut || '|' || motif_reponse || '|' || est_active FROM projet.affectation_projet WHERE id = '{versV1.Id}'")).Should().Be("ANNULEE|Plan de charge|false");
        (await ActivesAsync(p)).Should().Be("1");
        _evenements.Pour(p).Last().Should().Be(new ProjetReaffecte(p, versV1.Id, versV2.Id, Id("D1"), Id("V1"), Id("V2"), Id("dir"), "Plan de charge"));
        (await Client(f, "chefV").GetAsync($"/api/projets/{p}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await Client(f, "chefV2").GetAsync($"/api/projets/{p}")).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Reaffectation_d_une_acceptee_sans_affectation_plus_bas_seulement()
    {
        await using var f = Fabrique();
        var p = await ProjetDuDirecteurAsync(f);
        var versV1 = await AffecterAsync(f, "dir", p, "V1");
        await AccepterAsync(f, "chefV", p, versV1.Id);
        var versS1 = await AffecterAsync(f, "chefV", p, "S1");

        // versV1 a une affectation plus bas : elle n'est plus active.
        (await Client(f, "dir").PostAsJsonAsync(Url(p, versV1.Id, "reaffectation"), new ReaffecterProjetDto(Id("V2"), "Retrait"))).StatusCode.Should().Be(HttpStatusCode.Conflict);

        var versS2 = await LireAsync(await Client(f, "chefV").PostAsJsonAsync(Url(p, versS1.Id, "reaffectation"), new ReaffecterProjetDto(Id("S2"), "Rééquilibrage")), HttpStatusCode.Created);
        versS2.PrecedenteId.Should().Be(versV1.Id);
        await AccepterAsync(f, "chefS2", p, versS2.Id);
        (await CheminProjetAsync(p)).Should().Be(Chemin("D1", "V1", "S2"));
        (await ProjetAsync(f, "chefS2", p)).Statut.Should().Be(StatutDeProjet.EnCours);

        // Acceptée et active : réaffectable ; le projet repasse par la division puis attend S1.
        var retour = await LireAsync(await Client(f, "chefV").PostAsJsonAsync(Url(p, versS2.Id, "reaffectation"), new ReaffecterProjetDto(Id("S1"), "Retour")), HttpStatusCode.Created);
        retour.PrecedenteId.Should().Be(versV1.Id);
        var projet = await ProjetAsync(f, "chefV", p);
        projet.EntitePorteuseId.Should().Be(Id("V1"));
        projet.Statut.Should().Be(StatutDeProjet.EnAffectation);
        (await CheminProjetAsync(p)).Should().Be(Chemin("D1", "V1"));
        (await ActivesAsync(p)).Should().Be("1");
    }

    [Fact]
    public async Task Refus_cible_non_enfant_double_affectation_hors_perimetre_sans_droit_et_inconnus()
    {
        await using var f = Fabrique();
        var p = await ProjetDuDirecteurAsync(f);
        var dir = Client(f, "dir");

        (await dir.PostAsJsonAsync(Url(p), new AffecterProjetDto(Id("S1")))).StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity); // petit-enfant
        (await dir.PostAsJsonAsync(Url(p), new AffecterProjetDto(Id("D1")))).StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity); // elle-même
        (await dir.PostAsJsonAsync(Url(p), new AffecterProjetDto(Guid.NewGuid()))).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await dir.PostAsJsonAsync(Url(p), new AffecterProjetDto(Guid.Empty))).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await dir.PostAsJsonAsync(Url(Guid.NewGuid()), new AffecterProjetDto(Id("V1")))).StatusCode.Should().Be(HttpStatusCode.NotFound);

        var versV1 = await AffecterAsync(f, "dir", p, "V1");
        (await dir.PostAsJsonAsync(Url(p), new AffecterProjetDto(Id("V2")))).StatusCode.Should().Be(HttpStatusCode.Conflict); // double affectation
        (await ScalarAsync($"SELECT count(*) FROM projet.affectation_projet WHERE projet_id = '{p}'")).Should().Be("1");

        // Hors périmètre de lecture : 404, quelle que soit l'action.
        (await Client(f, "chefS3").PostAsJsonAsync(Url(p), new AffecterProjetDto(Id("V2")))).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await Client(f, "chefS").PostAsync(Url(p, versV1.Id, "acceptation"), null)).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await Client(f, "simple").PostAsJsonAsync(Url(p, versV1.Id, "renvoi"), new RenvoyerAffectationDto("Non"))).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await Client(f, "chefS").GetAsync(Url(p))).StatusCode.Should().Be(HttpStatusCode.NotFound);

        // Dans le périmètre mais sans le droit d'agir : 403.
        (await Client(f, "chefV").PostAsJsonAsync(Url(p), new AffecterProjetDto(Id("V2")))).StatusCode.Should().Be(HttpStatusCode.Forbidden); // ne détient pas le projet
        (await dir.PostAsync(Url(p, versV1.Id, "acceptation"), null)).StatusCode.Should().Be(HttpStatusCode.Forbidden); // n'est pas la cible
        (await dir.PostAsJsonAsync(Url(p, versV1.Id, "renvoi"), new RenvoyerAffectationDto("Non"))).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await Client(f, "delegVSans").PostAsync(Url(p, versV1.Id, "acceptation"), null)).StatusCode.Should().Be(HttpStatusCode.Forbidden); // délégation sans droit d'affecter
        (await dir.PostAsync(Url(p, Guid.NewGuid(), "acceptation"), null)).StatusCode.Should().Be(HttpStatusCode.Forbidden); // garde PeutRepondreAffectation d'abord (H-079)
        (await Client(f, "chefV").PostAsync(Url(p, Guid.NewGuid(), "acceptation"), null)).StatusCode.Should().Be(HttpStatusCode.NotFound);

        // Une acceptation ne se rejoue pas.
        await AccepterAsync(f, "chefV", p, versV1.Id);
        (await Client(f, "chefV").PostAsync(Url(p, versV1.Id, "acceptation"), null)).StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await Client(f, "chefV").PostAsJsonAsync(Url(p, versV1.Id, "renvoi"), new RenvoyerAffectationDto("Trop tard"))).StatusCode.Should().Be(HttpStatusCode.Conflict);

        // Projet porté par un service (EN_COURS) : plus d'affectation.
        var r = await Client(f, "chefS").PostAsJsonAsync("/api/projets", new CreerProjetDto("Projet de service", _dev));
        var duService = (await r.Content.ReadFromJsonAsync<ProjetDto>())!.Id;
        // Un chef de service n'a pas la capacité d'affecter (garde PeutAffecter, H-079) : 403 avant la règle « projet en cours » (422).
        (await Client(f, "chefS").PostAsJsonAsync(Url(duService), new AffecterProjetDto(Id("S2")))).StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Un_delegataire_au_droit_d_affecter_accepte_et_affecte_au_nom_de_l_entite()
    {
        await using var f = Fabrique();
        var p = await ProjetDuDirecteurAsync(f);
        var versV1 = await AffecterAsync(f, "dir", p, "V1");

        (await AccepterAsync(f, "delegV", p, versV1.Id)).ReponduParId.Should().Be(Id("delegV"));
        var versS2 = await AffecterAsync(f, "delegV", p, "S2");
        versS2.AffecteParId.Should().Be(Id("delegV"));
        versS2.EntiteSourceId.Should().Be(Id("V1"));
        (await Client(f, "delegVSans").PostAsJsonAsync(Url(p, versS2.Id, "reaffectation"), new ReaffecterProjetDto(Id("S1"), "Non"))).StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Affectations_concurrentes_une_seule_aboutit_et_une_seule_reste_active()
    {
        await using var f = Fabrique();
        var p = await ProjetDuDirecteurAsync(f);
        var clients = Enumerable.Range(0, 10).Select(_ => Client(f, "dir")).ToList();

        var reponses = await Task.WhenAll(clients.Select((c, i) => c.PostAsJsonAsync(Url(p), new AffecterProjetDto(Id(i % 2 == 0 ? "V1" : "V2")))));

        reponses.Count(r => r.StatusCode == HttpStatusCode.Created).Should().Be(1);
        reponses.Count(r => r.StatusCode == HttpStatusCode.Conflict).Should().Be(9);
        (await ActivesAsync(p)).Should().Be("1");
        (await ScalarAsync($"SELECT count(*) FROM projet.affectation_projet WHERE projet_id = '{p}'")).Should().Be("1");
        _evenements.Pour(p).Should().ContainSingle();
    }

    [Fact]
    public async Task Aucun_evenement_n_est_publie_si_la_transaction_echoue()
    {
        await using var f = Fabrique();
        var p = await ProjetDuDirecteurAsync(f);
        var declencheur = "t_echec_" + _sfx;
        await Executer($"""
            CREATE FUNCTION projet.{declencheur}() RETURNS trigger LANGUAGE plpgsql AS $$
            BEGIN
              IF NEW.projet_id = '{p}' THEN RAISE EXCEPTION 'échec simulé'; END IF;
              RETURN NEW;
            END $$;
            CREATE TRIGGER {declencheur} BEFORE INSERT ON projet.affectation_projet FOR EACH ROW EXECUTE FUNCTION projet.{declencheur}();
            """);
        try
        {
            (await Client(f, "dir").PostAsJsonAsync(Url(p), new AffecterProjetDto(Id("V1")))).StatusCode.Should().Be(HttpStatusCode.InternalServerError);
        }
        finally
        {
            await Executer($"DROP TRIGGER {declencheur} ON projet.affectation_projet; DROP FUNCTION projet.{declencheur}();");
        }

        _evenements.Pour(p).Should().BeEmpty();
        (await ScalarAsync($"SELECT count(*) FROM projet.affectation_projet WHERE projet_id = '{p}'")).Should().Be("0");
        (await AffecterAsync(f, "dir", p, "V1")).Statut.Should().Be(StatutDAffectation.EnAttente);
        _evenements.Pour(p).Should().ContainSingle();
    }

    /// <summary>Gestionnaire de test : retient chaque événement et vérifie, sur une autre connexion, que son affectation est déjà validée en base.</summary>
    private sealed class Enregistreur : IGestionnaireEvenement
    {
        private readonly ConcurrentQueue<(Guid Projet, IEvenementDomaine Evenement, bool Commite)> _recus = new();

        public string Chaine { get; set; } = "";

        public async Task TraiterAsync(IEvenementDomaine evenement, CancellationToken ct = default)
        {
            var (projet, affectation) = evenement switch
            {
                ProjetAffecte e => (e.ProjetId, e.AffectationId),
                AffectationAcceptee e => (e.ProjetId, e.AffectationId),
                AffectationRenvoyee e => (e.ProjetId, e.AffectationId),
                AffectationAnnulee e => (e.ProjetId, e.AffectationId),
                ProjetReaffecte e => (e.ProjetId, e.NouvelleAffectationId),
                _ => (Guid.Empty, Guid.Empty),
            };
            await using var c = new NpgsqlConnection(Chaine);
            await c.OpenAsync(ct);
            var trouvees = (long)(await new NpgsqlCommand($"SELECT count(*) FROM projet.affectation_projet WHERE id = '{affectation}'", c).ExecuteScalarAsync(ct))!;
            _recus.Enqueue((projet, evenement, trouvees == 1));
        }

        public List<IEvenementDomaine> Pour(Guid projet) => [.. _recus.Where(r => r.Projet == projet).Select(r => r.Evenement)];

        public bool VusCommites(Guid projet) => _recus.Where(r => r.Projet == projet).All(r => r.Commite);
    }
}
