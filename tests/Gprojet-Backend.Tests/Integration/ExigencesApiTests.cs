using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Contracts.Exigences;
using Gprojet.Backend.Contracts.Projets;
using Gprojet.Backend.Infrastructure.Authentification;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Npgsql;

namespace Gprojet.Backend.Tests.Integration;

/// <summary>
/// Exigences, user stories, règles de gestion, glossaire et demandes de changement sur pg-test (P14-T04). D1 → V1 (chefV) → S1 (chefS ; a1 membre, a2 observateur, a3 hors équipe),
/// S2 (chefS2 ; b1). Test de validation : une demande de changement acceptée crée la version 2 courante de l'exigence, la version 1 reste consultable ;
/// la numérotation EXG est continue par projet (aussi en concurrence).
/// </summary>
[Collection(PgTestGroupe.Nom)]
[Trait("Category", "Integration")]
public sealed class ExigencesApiTests(PgTestFixture pg) : IAsyncLifetime
{
    private static readonly DateOnly Aujourdhui = DateOnly.FromDateTime(DateTime.UtcNow);
    private readonly string _sfx = Guid.NewGuid().ToString("N")[..8];
    private readonly Dictionary<string, Guid> _ids = [];
    private Guid _dev;

    private Guid Id(string cle) => _ids[cle];

    private string Mat(string agent) => agent + _sfx;

    private string Chemin(params string[] cles) => string.Join('.', cles.Select(c => Id(c).ToString("N")));

    public async Task InitializeAsync()
    {
        string[] agents = ["dir", "chefV", "chefS", "chefS2", "a1", "a2", "a3", "b1"];
        foreach (var k in agents.Concat(["D1", "V1", "S1", "S2"]))
        {
            _ids[k] = Guid.CreateVersion7();
        }

        var entites = new (string Cle, string Niveau, string? Parent, string Chemin, string Chef)[]
        {
            ("D1", "DIRECTION", null, Chemin("D1"), "dir"),
            ("V1", "DIVISION", "D1", Chemin("D1", "V1"), "chefV"),
            ("S1", "SERVICE", "V1", Chemin("D1", "V1", "S1"), "chefS"),
            ("S2", "SERVICE", "V1", Chemin("D1", "V1", "S2"), "chefS2"),
        };
        var sql = string.Concat(entites.Select(e =>
            $"INSERT INTO org.entite_organisationnelle (id, code, libelle, niveau, parent_id, chemin) VALUES ('{Id(e.Cle)}', '{e.Cle}{_sfx}', 'E {e.Cle}', '{e.Niveau}', {(e.Parent is null ? "NULL" : $"'{Id(e.Parent)}'")}, '{e.Chemin}');\n"));
        var rattachement = entites.ToDictionary(e => e.Chef, e => e.Cle);
        foreach (var a in new[] { "a1", "a2", "a3" })
        {
            rattachement[a] = "S1";
        }

        rattachement["b1"] = "S2";
        sql += string.Concat(agents.Select(a =>
            $"INSERT INTO org.agent (id, matricule, nom, prenom, email, entite_id, actif) VALUES ('{Id(a)}', '{Mat(a)}', 'Nom{a}', 'Prenom', '{a}{_sfx}@x.ma', '{Id(rattachement[a])}', true);\n" +
            $"INSERT INTO org.rattachement (agent_id, entite_id, date_debut) VALUES ('{Id(a)}', '{Id(rattachement[a])}', '{Aujourdhui.AddDays(-30).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}');\n"));
        sql += string.Concat(entites.Select(e => $"UPDATE org.entite_organisationnelle SET responsable_id = '{Id(e.Chef)}' WHERE id = '{Id(e.Cle)}';\n"));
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

    private WebApplicationFactory<Program> Fabrique() => new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
    {
        b.UseEnvironment("Development");
        b.UseSetting("ConnectionStrings:Gp", pg.Chaine);
    });

    private HttpClient Client(WebApplicationFactory<Program> f, string agent)
    {
        var c = f.CreateClient();
        c.DefaultRequestHeaders.Add(DevAuthHandler.EnTete, Mat(agent));
        return c;
    }

    private async Task<Guid> ProjetAsync(WebApplicationFactory<Program> f)
    {
        var r = await Client(f, "dir").PostAsJsonAsync("/api/projets", new CreerProjetDto("Projet exigences", _dev));
        r.StatusCode.Should().Be(HttpStatusCode.Created, await r.Content.ReadAsStringAsync());
        var p = (await r.Content.ReadFromJsonAsync<ProjetDto>())!.Id;
        await Affecter(f, "dir", p, "V1", "chefV");
        await Affecter(f, "chefV", p, "S1", "chefS");
        foreach (var (agent, role) in new[] { ("a1", RoleDeProjet.Membre), ("a2", RoleDeProjet.Observateur) })
        {
            (await Client(f, "chefS").PostAsJsonAsync($"/api/projets/{p}/membres", new AjouterMembreDto(Id(agent), role))).StatusCode.Should().Be(HttpStatusCode.Created);
        }

        return p;
    }

    private async Task Affecter(WebApplicationFactory<Program> f, string acteur, Guid p, string cible, string accepteur)
    {
        var r = await Client(f, acteur).PostAsJsonAsync($"/api/projets/{p}/affectations", new AffecterProjetDto(Id(cible)));
        r.StatusCode.Should().Be(HttpStatusCode.Created, await r.Content.ReadAsStringAsync());
        var aff = (await r.Content.ReadFromJsonAsync<AffectationDto>())!;
        (await Client(f, accepteur).PostAsync($"/api/projets/{p}/affectations/{aff.Id}/acceptation", null)).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    private static string Exg(Guid p, string suite = "") => $"/api/projets/{p}/exigences{suite}";

    private static SaisieExigenceDto Saisie(string titre = "Exigence", string? description = null) => new(TypeDeExigence.Fonctionnelle, titre, description);

    private async Task<ExigenceDto> ExigenceAsync(WebApplicationFactory<Program> f, Guid p, string agent = "chefS", string titre = "Exigence", string? description = null)
    {
        var r = await Client(f, agent).PostAsJsonAsync(Exg(p), Saisie(titre, description));
        r.StatusCode.Should().Be(HttpStatusCode.Created, await r.Content.ReadAsStringAsync());
        return (await r.Content.ReadFromJsonAsync<ExigenceDto>())!;
    }

    private async Task<DemandeChangementDto> DemandeAsync(WebApplicationFactory<Program> f, Guid p, Guid? exigenceId, string agent = "a1", string? titrePropose = null, bool analyser = true)
    {
        var r = await Client(f, agent).PostAsJsonAsync($"/api/projets/{p}/demandes-changement", new SaisieDemandeChangementDto("Changer", "Pourquoi", exigenceId, titrePropose));
        r.StatusCode.Should().Be(HttpStatusCode.Created, await r.Content.ReadAsStringAsync());
        var d = (await r.Content.ReadFromJsonAsync<DemandeChangementDto>())!;
        if (analyser)
        {
            var a = await Client(f, agent).PutAsJsonAsync($"/api/projets/{p}/demandes-changement/{d.Id}/analyse", new AnalyseDemandeChangementDto("Impact modéré", 3.5m));
            a.StatusCode.Should().Be(HttpStatusCode.OK, await a.Content.ReadAsStringAsync());
            d = (await a.Content.ReadFromJsonAsync<DemandeChangementDto>())!;
        }

        return d;
    }

    private static string Dc(Guid p, Guid d, string suite) => $"/api/projets/{p}/demandes-changement/{d}/{suite}";

    [Fact]
    public async Task Numerotation_continue_par_projet_et_sans_doublon_en_concurrence()
    {
        await using var f = Fabrique();
        var p1 = await ProjetAsync(f);
        var p2 = await ProjetAsync(f);

        var a = await ExigenceAsync(f, p1);
        var b = await ExigenceAsync(f, p1);
        var c = await ExigenceAsync(f, p1);
        new[] { a.Numero, b.Numero, c.Numero }.Should().Equal(1, 2, 3);
        c.Code.Should().Be("EXG-003");
        (await ExigenceAsync(f, p2)).Numero.Should().Be(1, "chaque projet a sa propre numérotation");

        var paralleles = await Task.WhenAll(Enumerable.Range(0, 8).Select(i => ExigenceAsync(f, p2, titre: $"Parallèle {i}")));
        paralleles.Select(e => e.Numero).Order().Should().Equal(Enumerable.Range(2, 8));

        // Même numérotation continue pour les user stories, règles et demandes.
        var us = await Client(f, "chefS").PostAsJsonAsync($"/api/projets/{p1}/user-stories", new SaisieUserStoryDto("administrateur", "créer un compte"));
        (await us.Content.ReadFromJsonAsync<UserStoryDto>())!.Code.Should().Be("US-001");
        var rg = await Client(f, "chefS").PostAsJsonAsync($"/api/projets/{p1}/regles-gestion", new SaisieRegleGestionDto("Unicité", "Un matricule est unique."));
        (await rg.Content.ReadFromJsonAsync<RegleGestionDto>())!.Code.Should().Be("RG-001");
        (await DemandeAsync(f, p1, null, analyser: false)).Code.Should().Be("DC-001");
    }

    [Fact]
    public async Task Demande_de_changement_acceptee_cree_la_version_2_et_conserve_la_version_1()
    {
        await using var f = Fabrique();
        var p = await ProjetAsync(f);
        var v1 = await ExigenceAsync(f, p, titre: "Titre initial", description: "Description <b>initiale</b>");
        var story = await (await Client(f, "chefS").PostAsJsonAsync($"/api/projets/{p}/user-stories", new SaisieUserStoryDto("agent", "exporter", ExigenceId: v1.Id)))
            .Content.ReadFromJsonAsync<UserStoryDto>();
        var demande = await DemandeAsync(f, p, v1.Id, titrePropose: "Titre modifié");
        demande.Statut.Should().Be(StatutDeDemandeChangement.EnAnalyse);
        demande.ImpactChargeJh.Should().Be(3.5m);

        var decision = await Client(f, "chefS").PostAsJsonAsync(Dc(p, demande.Id, "acceptation"), new DecisionDemandeChangementDto("Accepté"));
        decision.StatusCode.Should().Be(HttpStatusCode.OK, await decision.Content.ReadAsStringAsync());
        (await decision.Content.ReadFromJsonAsync<DemandeChangementDto>())!.Statut.Should().Be(StatutDeDemandeChangement.Acceptee);

        var liste = (await Client(f, "chefS").GetFromJsonAsync<PageDto<ExigenceDto>>(Exg(p)))!;
        liste.Elements.Should().ContainSingle();
        var courante = liste.Elements[0];
        courante.Version.Should().Be(2);
        courante.EstCourante.Should().BeTrue();
        courante.Numero.Should().Be(1);
        courante.Titre.Should().Be("Titre modifié");
        courante.Description.Should().Be("Description <b>initiale</b>", "le texte est conservé brut, jamais interprété");
        courante.Statut.Should().Be(StatutDeExigence.Validee);

        var versions = (await Client(f, "chefS").GetFromJsonAsync<List<ExigenceDto>>(Exg(p, $"/{courante.Id}/versions")))!;
        versions.Select(v => v.Version).Should().Equal(2, 1);
        versions[1].Titre.Should().Be("Titre initial");
        versions[1].EstCourante.Should().BeFalse();
        versions[1].Statut.Should().Be(StatutDeExigence.Obsolete);
        (await Client(f, "chefS").GetFromJsonAsync<List<ExigenceDto>>(Exg(p, $"/{v1.Id}/versions")))!.Should().HaveCount(2, "l'historique est consultable depuis l'ancienne version");
        (await Client(f, "chefS").GetFromJsonAsync<ExigenceDto>(Exg(p, $"/{v1.Id}")))!.Titre.Should().Be("Titre initial");

        // La user story suit la version courante ; l'ancienne version est en lecture seule.
        (await Client(f, "chefS").GetFromJsonAsync<UserStoryDto>($"/api/projets/{p}/user-stories/{story!.Id}"))!.ExigenceId.Should().Be(courante.Id);
        (await Client(f, "chefS").PutAsJsonAsync(Exg(p, $"/{v1.Id}"), Saisie("Piratage"))).StatusCode.Should().Be(HttpStatusCode.Conflict);

        // Double décision : 409. Le numéro suivant continue (la version n'a pas consommé de numéro).
        (await Client(f, "chefS").PostAsJsonAsync(Dc(p, demande.Id, "acceptation"), new DecisionDemandeChangementDto())).StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await Client(f, "chefS").PostAsJsonAsync(Dc(p, demande.Id, "rejet"), new DecisionDemandeChangementDto("Trop tard"))).StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await ExigenceAsync(f, p)).Numero.Should().Be(2);
    }

    [Fact]
    public async Task Decision_reservee_a_un_chef_autre_que_le_demandeur_et_motif_de_rejet_obligatoire()
    {
        await using var f = Fabrique();
        var p = await ProjetAsync(f);
        var e = await ExigenceAsync(f, p);

        var agent = await DemandeAsync(f, p, e.Id, "a1");
        (await Client(f, "a1").PostAsJsonAsync(Dc(p, agent.Id, "acceptation"), new DecisionDemandeChangementDto())).StatusCode.Should().Be(HttpStatusCode.Forbidden, "un agent ne décide pas");

        var chef = await DemandeAsync(f, p, e.Id, "chefS");
        (await Client(f, "chefS").PostAsJsonAsync(Dc(p, chef.Id, "acceptation"), new DecisionDemandeChangementDto())).StatusCode.Should().Be(HttpStatusCode.Forbidden, "séparation des tâches");
        (await Client(f, "chefS").PostAsJsonAsync(Dc(p, chef.Id, "rejet"), new DecisionDemandeChangementDto("non"))).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await Client(f, "chefV").PostAsJsonAsync(Dc(p, chef.Id, "rejet"), new DecisionDemandeChangementDto("  "))).StatusCode.Should().Be(HttpStatusCode.BadRequest, "rejet sans motif");
        var rejet = await Client(f, "chefV").PostAsJsonAsync(Dc(p, chef.Id, "rejet"), new DecisionDemandeChangementDto("Hors périmètre"));
        rejet.StatusCode.Should().Be(HttpStatusCode.OK);
        var rejetee = (await rejet.Content.ReadFromJsonAsync<DemandeChangementDto>())!;
        rejetee.Statut.Should().Be(StatutDeDemandeChangement.Rejetee);
        rejetee.MotifDecision.Should().Be("Hors périmètre");
        (await Client(f, "chefS").GetFromJsonAsync<PageDto<ExigenceDto>>(Exg(p)))!.Elements.Single().Version.Should().Be(1, "un rejet ne crée pas de version");

        // Non analysée : on ne peut pas accepter (422).
        var brute = await DemandeAsync(f, p, e.Id, "a1", analyser: false);
        (await Client(f, "chefV").PostAsJsonAsync(Dc(p, brute.Id, "acceptation"), new DecisionDemandeChangementDto())).StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        // Analyse invalide : impact négatif ou hors borne (400).
        var mauvaise = await Client(f, "a1").PutAsJsonAsync($"/api/projets/{p}/demandes-changement/{brute.Id}/analyse", new AnalyseDemandeChangementDto("x", -1m));
        mauvaise.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await Client(f, "a1").PutAsJsonAsync($"/api/projets/{p}/demandes-changement/{brute.Id}/analyse", new AnalyseDemandeChangementDto("x", 100000m))).StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Critere_gherkin_invalide_refuse_et_user_story_limitee_au_meme_projet()
    {
        await using var f = Fabrique();
        var p = await ProjetAsync(f);
        var autre = await ProjetAsync(f);
        var exigenceAutre = await ExigenceAsync(f, autre);
        var url = $"/api/projets/{p}/user-stories";

        (await Client(f, "chefS").PostAsJsonAsync(url, new SaisieUserStoryDto("agent", "voir", ExigenceId: exigenceAutre.Id))).StatusCode
            .Should().Be(HttpStatusCode.UnprocessableEntity, "l'exigence d'un autre projet est refusée");
        (await Client(f, "chefS").PostAsJsonAsync(url, new SaisieUserStoryDto("", "voir"))).StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var story = (await (await Client(f, "chefS").PostAsJsonAsync(url, new SaisieUserStoryDto("agent", "voir"))).Content.ReadFromJsonAsync<UserStoryDto>())!;
        var criteres = $"{url}/{story.Id}/criteres";
        (await Client(f, "chefS").PostAsJsonAsync(criteres, new SaisieCritereAcceptationDto("", "je clique", "ça marche"))).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await Client(f, "chefS").PostAsJsonAsync(criteres, new SaisieCritereAcceptationDto("un agent connecté\nOu pas", "je clique", "ça marche"))).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await Client(f, "chefS").PostAsJsonAsync(criteres, new SaisieCritereAcceptationDto("un agent connecté", new string('x', 501), "ça marche"))).StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var ok = await Client(f, "chefS").PostAsJsonAsync(criteres, new SaisieCritereAcceptationDto("un agent connecté", "il clique sur exporter", "un fichier est téléchargé"));
        ok.StatusCode.Should().Be(HttpStatusCode.OK, await ok.Content.ReadAsStringAsync());
        var avecCritere = (await ok.Content.ReadFromJsonAsync<UserStoryDto>())!;
        avecCritere.Criteres.Should().ContainSingle().Which.Ordre.Should().Be(1);
        var supprime = await Client(f, "chefS").DeleteAsync($"{criteres}/{avecCritere.Criteres[0].Id}");
        (await supprime.Content.ReadFromJsonAsync<UserStoryDto>())!.Criteres.Should().BeEmpty();

        // Demande ciblant une exigence d'un autre projet : 422 ; champs proposés sans cible : 400.
        (await Client(f, "chefS").PostAsJsonAsync($"/api/projets/{p}/demandes-changement", new SaisieDemandeChangementDto("t", "d", exigenceAutre.Id))).StatusCode
            .Should().Be(HttpStatusCode.UnprocessableEntity);
        (await Client(f, "chefS").PostAsJsonAsync($"/api/projets/{p}/demandes-changement", new SaisieDemandeChangementDto("t", "d", null, "Nouveau titre"))).StatusCode
            .Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Glossaire_terme_unique_par_projet_insensible_a_la_casse()
    {
        await using var f = Fabrique();
        var p = await ProjetAsync(f);
        var autre = await ProjetAsync(f);
        var url = $"/api/projets/{p}/glossaire";

        var premier = await Client(f, "chefS").PostAsJsonAsync(url, new SaisieTermeGlossaireDto("Matricule", "Identifiant d'un agent."));
        premier.StatusCode.Should().Be(HttpStatusCode.Created, await premier.Content.ReadAsStringAsync());
        (await Client(f, "chefS").PostAsJsonAsync(url, new SaisieTermeGlossaireDto("matricule", "Doublon."))).StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await Client(f, "chefS").PostAsJsonAsync($"/api/projets/{autre}/glossaire", new SaisieTermeGlossaireDto("Matricule", "Autre projet."))).StatusCode
            .Should().Be(HttpStatusCode.Created, "l'unicité est par projet");

        var terme = (await premier.Content.ReadFromJsonAsync<TermeGlossaireDto>())!;
        (await Client(f, "chefS").DeleteAsync($"{url}/{terme.Id}")).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await Client(f, "chefS").PostAsJsonAsync(url, new SaisieTermeGlossaireDto("Matricule", "Recréé après suppression."))).StatusCode.Should().Be(HttpStatusCode.Created);
        (await Client(f, "chefS").PostAsJsonAsync(url, new SaisieTermeGlossaireDto("", "x"))).StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Perimetre_observateur_et_statuts_des_exigences()
    {
        await using var f = Fabrique();
        var p = await ProjetAsync(f);
        var e = await ExigenceAsync(f, p, "a1");

        // Périmètre : hors périmètre = 404 sur chaque famille ; lecture seule pour l'observateur = 403 en écriture.
        foreach (var agent in new[] { "chefS2", "b1" })
        {
            (await Client(f, agent).GetAsync(Exg(p))).StatusCode.Should().Be(HttpStatusCode.NotFound);
            (await Client(f, agent).GetAsync($"/api/projets/{p}/user-stories")).StatusCode.Should().Be(HttpStatusCode.NotFound);
            (await Client(f, agent).GetAsync($"/api/projets/{p}/demandes-changement")).StatusCode.Should().Be(HttpStatusCode.NotFound);
            (await Client(f, agent).GetAsync($"/api/projets/{p}/glossaire")).StatusCode.Should().Be(HttpStatusCode.NotFound);
            (await Client(f, agent).GetAsync($"/api/projets/{p}/regles-gestion")).StatusCode.Should().Be(HttpStatusCode.NotFound);
            (await Client(f, agent).PostAsJsonAsync(Exg(p), Saisie())).StatusCode.Should().Be(HttpStatusCode.NotFound);
        }

        (await Client(f, "a2").GetAsync(Exg(p))).StatusCode.Should().Be(HttpStatusCode.OK);
        (await Client(f, "a2").PostAsJsonAsync(Exg(p), Saisie())).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await Client(f, "a2").PostAsJsonAsync($"/api/projets/{p}/glossaire", new SaisieTermeGlossaireDto("t", "d"))).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await Client(f, "a2").PostAsJsonAsync($"/api/projets/{p}/demandes-changement", new SaisieDemandeChangementDto("t", "d"))).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await Client(f, "a3").PostAsJsonAsync(Exg(p), Saisie())).StatusCode.Should().Be(HttpStatusCode.NotFound, "agent hors équipe : projet invisible");

        // Statuts : transitions valides, validation réservée aux chefs, modification refusée une fois validée.
        string Statut(Guid id) => Exg(p, $"/{id}/statut");
        (await Client(f, "a1").PutAsJsonAsync(Statut(e.Id), new ChangerStatutExigenceDto(StatutDeExigence.Validee))).StatusCode.Should().Be(HttpStatusCode.Conflict, "Brouillon vers Validée n'existe pas");
        (await Client(f, "a1").PutAsJsonAsync(Statut(e.Id), new ChangerStatutExigenceDto(StatutDeExigence.AValider))).StatusCode.Should().Be(HttpStatusCode.OK);
        (await Client(f, "a1").PutAsJsonAsync(Statut(e.Id), new ChangerStatutExigenceDto(StatutDeExigence.Validee))).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        var validee = await Client(f, "chefS").PutAsJsonAsync(Statut(e.Id), new ChangerStatutExigenceDto(StatutDeExigence.Validee));
        validee.StatusCode.Should().Be(HttpStatusCode.OK, await validee.Content.ReadAsStringAsync());
        (await Client(f, "chefS").PutAsJsonAsync(Exg(p, $"/{e.Id}"), Saisie("Autre"))).StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await Client(f, "chefS").DeleteAsync(Exg(p, $"/{e.Id}"))).StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await Client(f, "a1").PutAsJsonAsync(Exg(p, $"/{e.Id}/statut"), new ChangerStatutExigenceDto((StatutDeExigence)99))).StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Liste_filtrable_et_paginee_des_exigences_courantes()
    {
        await using var f = Fabrique();
        var p = await ProjetAsync(f);
        for (var i = 1; i <= 5; i++)
        {
            await ExigenceAsync(f, p, titre: i % 2 == 0 ? $"Export {i}" : $"Import {i}");
        }

        var nonFonctionnelle = await Client(f, "chefS").PostAsJsonAsync(Exg(p), new SaisieExigenceDto(TypeDeExigence.NonFonctionnelle, "Performance", Priorite: PrioriteDeExigence.Must));
        nonFonctionnelle.StatusCode.Should().Be(HttpStatusCode.Created);

        var page = (await Client(f, "chefS").GetFromJsonAsync<PageDto<ExigenceDto>>(Exg(p) + "?page=2&taille=4"))!;
        page.Total.Should().Be(6);
        page.Elements.Select(e => e.Numero).Should().Equal(5, 6);
        (await Client(f, "chefS").GetFromJsonAsync<PageDto<ExigenceDto>>(Exg(p) + "?type=NonFonctionnelle"))!.Elements.Should().ContainSingle().Which.Titre.Should().Be("Performance");
        (await Client(f, "chefS").GetFromJsonAsync<PageDto<ExigenceDto>>(Exg(p) + "?q=EXPORT"))!.Total.Should().Be(2);
        (await Client(f, "chefS").GetFromJsonAsync<PageDto<ExigenceDto>>(Exg(p) + "?q=100%25"))!.Total.Should().Be(0, "les jokers LIKE sont échappés");
        (await Client(f, "chefS").GetFromJsonAsync<PageDto<ExigenceDto>>(Exg(p) + "?priorite=Must"))!.Total.Should().Be(1);
        (await Client(f, "chefS").GetAsync(Exg(p) + "?type=Inconnu")).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await Client(f, "chefS").PostAsJsonAsync(Exg(p), Saisie(new string('t', 251)))).StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }
}
