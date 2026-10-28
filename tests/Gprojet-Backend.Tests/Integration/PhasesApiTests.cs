using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Gprojet.Backend.Contracts.Planification;
using Gprojet.Backend.Contracts.Projets;
using Gprojet.Backend.Infrastructure.Authentification;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Npgsql;

namespace Gprojet.Backend.Tests.Integration;

/// <summary>
/// Phases et livrables sur pg-test (P6-T02, H-091). D1 → V1 (chefV) → S1 (chefS ; a1, a2 ; delegS reçoit le droit d'affecter,
/// delegSans seulement celui de créer), S2 (chefS2 ; b1). Projets créés par le directeur, affectés à V1 puis S1 : EN_COURS.
/// </summary>
[Collection(PgTestGroupe.Nom)]
[Trait("Category", "Integration")]
public sealed class PhasesApiTests(PgTestFixture pg) : IAsyncLifetime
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
        string[] agents = ["dir", "chefV", "chefS", "chefS2", "a1", "a2", "a3", "b1", "inactif", "delegS", "delegSans"];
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
        foreach (var a in new[] { "a1", "a2", "a3", "inactif", "delegS", "delegSans" })
        {
            rattachement[a] = "S1";
        }

        rattachement["b1"] = "S2";
        sql += string.Concat(agents.Select(a =>
            $"INSERT INTO org.agent (id, matricule, nom, prenom, email, entite_id, actif) VALUES ('{Id(a)}', '{Mat(a)}', 'Nom{a}', 'Prenom', '{a}{_sfx}@x.ma', '{Id(rattachement[a])}', {(a == "inactif" ? "false" : "true")});\n" +
            $"INSERT INTO org.rattachement (agent_id, entite_id, date_debut) VALUES ('{Id(a)}', '{Id(rattachement[a])}', '{Aujourdhui.AddDays(-30):yyyy-MM-dd}');\n"));
        sql += string.Concat(entites.Select(e => $"UPDATE org.entite_organisationnelle SET responsable_id = '{Id(e.Chef)}' WHERE id = '{Id(e.Cle)}';\n"));
        var debut = Aujourdhui.AddDays(-2).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var fin = Aujourdhui.AddDays(10).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        sql += $"""
            INSERT INTO org.delegation (delegant_id, delegataire_id, entite_id, date_debut, date_fin, peut_creer_projet, peut_affecter) VALUES
              ('{Id("chefS")}', '{Id("delegS")}', '{Id("S1")}', '{debut}', '{fin}', false, true),
              ('{Id("chefS")}', '{Id("delegSans")}', '{Id("S1")}', '{debut}', '{fin}', true, false);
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


    private static string Url(Guid projet, string suite = "phases") => $"/api/projets/{projet}/{suite}";

    private async Task<Guid> ProjetEnCoursAsync(WebApplicationFactory<Program> f)
    {
        var r = await Client(f, "dir").PostAsJsonAsync("/api/projets", new CreerProjetDto("Projet phases", _dev));
        r.StatusCode.Should().Be(HttpStatusCode.Created, await r.Content.ReadAsStringAsync());
        var p = (await r.Content.ReadFromJsonAsync<ProjetDto>())!.Id;
        await Affecter(f, "dir", p, "V1", "chefV");
        await Affecter(f, "chefV", p, "S1", "chefS");
        foreach (var (agent, role) in new[] { ("a1", RoleDeProjet.Membre), ("a2", RoleDeProjet.Observateur) })
        {
            (await Client(f, "chefS").PostAsJsonAsync(Url(p, "membres"), new AjouterMembreDto(Id(agent), role))).StatusCode.Should().Be(HttpStatusCode.Created);
        }

        // Le type peut instancier des phases : on repart d'une liste vide pour des ordres maîtrisés.
        await Executer($"UPDATE planif.phase SET est_supprime = true WHERE projet_id = '{p}'");
        return p;
    }

    private async Task Affecter(WebApplicationFactory<Program> f, string acteur, Guid p, string cible, string accepteur)
    {
        var r = await Client(f, acteur).PostAsJsonAsync($"/api/projets/{p}/affectations", new AffecterProjetDto(Id(cible)));
        r.StatusCode.Should().Be(HttpStatusCode.Created, await r.Content.ReadAsStringAsync());
        var aff = (await r.Content.ReadFromJsonAsync<AffectationDto>())!;
        (await Client(f, accepteur).PostAsync($"/api/projets/{p}/affectations/{aff.Id}/acceptation", null)).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    private static async Task<PhaseDto> CreerAsync(HttpClient c, Guid p, string nom)
    {
        var r = await c.PostAsJsonAsync(Url(p), new SaisiePhaseDto(nom));
        r.StatusCode.Should().Be(HttpStatusCode.Created, await r.Content.ReadAsStringAsync());
        return (await r.Content.ReadFromJsonAsync<PhaseDto>())!;
    }

    private static async Task<List<PhaseDto>> ListerAsync(HttpClient c, Guid p) => (await c.GetFromJsonAsync<List<PhaseDto>>(Url(p)))!;

    [Fact]
    public async Task Deplacer_phase_4_en_position_2_ordres_1_a_n_continus()
    {
        await using var f = Fabrique();
        var p = await ProjetEnCoursAsync(f);
        var chef = Client(f, "chefS");
        var phases = new List<PhaseDto>();
        foreach (var n in new[] { "P1", "P2", "P3", "P4", "P5" })
        {
            phases.Add(await CreerAsync(chef, p, n));
        }

        phases.Select(x => x.Ordre).Should().Equal(1, 2, 3, 4, 5);

        var r = await chef.PutAsJsonAsync(Url(p, $"phases/{phases[3].Id}/ordre"), new DeplacerPhaseDto(2));
        r.StatusCode.Should().Be(HttpStatusCode.OK, await r.Content.ReadAsStringAsync());
        var apres = (await r.Content.ReadFromJsonAsync<List<PhaseDto>>())!;
        apres.Select(x => x.Nom).Should().Equal("P1", "P4", "P2", "P3", "P5");
        apres.Select(x => x.Ordre).Should().Equal(1, 2, 3, 4, 5);
        (await ListerAsync(chef, p)).Select(x => x.Ordre).Should().Equal(1, 2, 3, 4, 5);

        // Insertion en position 1 à la création ; position hors bornes = fin de liste.
        (await chef.PostAsJsonAsync(Url(p), new SaisiePhaseDto("Tete", Ordre: 1))).StatusCode.Should().Be(HttpStatusCode.Created);
        (await chef.PutAsJsonAsync(Url(p, $"phases/{phases[0].Id}/ordre"), new DeplacerPhaseDto(99))).StatusCode.Should().Be(HttpStatusCode.OK);
        var liste = await ListerAsync(chef, p);
        liste.Select(x => x.Nom).Should().Equal("Tete", "P4", "P2", "P3", "P5", "P1");
        liste.Select(x => x.Ordre).Should().Equal(1, 2, 3, 4, 5, 6);
        (await chef.PutAsJsonAsync(Url(p, $"phases/{phases[0].Id}/ordre"), new DeplacerPhaseDto(0))).StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Creations_et_deplacements_paralleles_ordres_1_a_n_sans_doublon()
    {
        await using var f = Fabrique();
        var p = await ProjetEnCoursAsync(f);
        var chef = Client(f, "chefS");
        var depart = new List<PhaseDto>();
        foreach (var n in new[] { "A", "B", "C" })
        {
            depart.Add(await CreerAsync(chef, p, n));
        }

        var creations = Enumerable.Range(0, 8).Select(i => Client(f, "chefS").PostAsJsonAsync(Url(p), new SaisiePhaseDto($"N{i}", Ordre: i % 2 == 0 ? 1 : null)));
        var deplacements = depart.Select((ph, i) => Client(f, "chefS").PutAsJsonAsync(Url(p, $"phases/{ph.Id}/ordre"), new DeplacerPhaseDto((short)(i + 2))));
        var reponses = await Task.WhenAll(creations.Concat(deplacements));

        reponses.Should().OnlyContain(r => r.StatusCode == HttpStatusCode.Created || r.StatusCode == HttpStatusCode.OK);
        var liste = await ListerAsync(chef, p);
        liste.Should().HaveCount(11);
        liste.Select(x => (int)x.Ordre).Should().Equal(Enumerable.Range(1, 11));
    }

    [Fact]
    public async Task Chevauchement_sans_pourcentage_400_avec_pourcentage_201_et_modification()
    {
        await using var f = Fabrique();
        var p = await ProjetEnCoursAsync(f);
        var chef = Client(f, "chefS");

        (await chef.PostAsJsonAsync(Url(p), new SaisiePhaseDto("X", ModeEnchainement: ModeEnchainementPhase.Chevauchement))).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await chef.PostAsJsonAsync(Url(p), new SaisiePhaseDto("", Code: "C"))).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await chef.PostAsJsonAsync(Url(p), new SaisiePhaseDto("X", DateDebutPrevue: new DateOnly(2027, 5, 2), DateFinPrevue: new DateOnly(2027, 5, 1)))).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await ListerAsync(chef, p)).Should().BeEmpty();

        var r = await chef.PostAsJsonAsync(Url(p), new SaisiePhaseDto("Dev", ModeEnchainement: ModeEnchainementPhase.Chevauchement, PctMinChevauchement: 30m,
            CriteresEntree: "Spécifications validées", CriteresSortie: "Recette OK"));
        r.StatusCode.Should().Be(HttpStatusCode.Created, await r.Content.ReadAsStringAsync());
        var phase = (await r.Content.ReadFromJsonAsync<PhaseDto>())!;
        (phase.Statut, phase.PctMinChevauchement, phase.CriteresSortie).Should().Be((StatutDePhase.AVenir, 30m, "Recette OK"));

        var sans = await chef.PutAsJsonAsync(Url(p, $"phases/{phase.Id}"), new SaisiePhaseDto("Dev", ModeEnchainement: ModeEnchainementPhase.Chevauchement, Version: phase.Version));
        sans.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var seq = await chef.PutAsJsonAsync(Url(p, $"phases/{phase.Id}"), new SaisiePhaseDto("Dev 2", PctMinChevauchement: 50m, Version: phase.Version));
        seq.StatusCode.Should().Be(HttpStatusCode.OK, await seq.Content.ReadAsStringAsync());
        var maj = (await seq.Content.ReadFromJsonAsync<PhaseDto>())!;
        (maj.Nom, maj.ModeEnchainement, maj.PctMinChevauchement).Should().Be(("Dev 2", ModeEnchainementPhase.Sequentiel, null));

        // Version périmée : 409.
        (await chef.PutAsJsonAsync(Url(p, $"phases/{phase.Id}"), new SaisiePhaseDto("Dev 3", Version: phase.Version))).StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Suppression_renumerote_refusee_409_si_taches_et_droits()
    {
        await using var f = Fabrique();
        var p = await ProjetEnCoursAsync(f);
        var chef = Client(f, "chefS");
        var a = await CreerAsync(chef, p, "A");
        var b = await CreerAsync(chef, p, "B");
        await CreerAsync(chef, p, "C");

        await Executer($"""
            INSERT INTO planif.tache (phase_id, projet_id, code_wbs, titre, ordre, statut_id)
            SELECT '{b.Id}', '{p}', '1.1', 'T', 1, s.id FROM planif.statut_workflow s JOIN planif.workflow w ON w.id = s.workflow_id
            WHERE w.type_element = 'TACHE' AND s.est_initial AND w.est_defaut LIMIT 1;
            """);
        (await chef.DeleteAsync(Url(p, $"phases/{b.Id}"))).StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await ListerAsync(chef, p)).Should().HaveCount(3);

        (await chef.DeleteAsync(Url(p, $"phases/{a.Id}"))).StatusCode.Should().Be(HttpStatusCode.NoContent);
        var restantes = await ListerAsync(chef, p);
        restantes.Select(x => (x.Nom, x.Ordre)).Should().Equal(("B", (short)1), ("C", (short)2));
        (await ScalarAsync($"SELECT est_supprime FROM planif.phase WHERE id = '{a.Id}'")).Should().Be("True");
        (await chef.DeleteAsync(Url(p, $"phases/{a.Id}"))).StatusCode.Should().Be(HttpStatusCode.NotFound);

        // Observateur : lecture seule (403) ; autre service : projet invisible (404) ; membre et délégataire : écrivent.
        (await Client(f, "a2").GetAsync(Url(p))).StatusCode.Should().Be(HttpStatusCode.OK);
        (await Client(f, "a2").PostAsJsonAsync(Url(p), new SaisiePhaseDto("Z"))).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await Client(f, "b1").GetAsync(Url(p))).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await Client(f, "b1").PostAsJsonAsync(Url(p), new SaisiePhaseDto("Z"))).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await Client(f, "a1").PostAsJsonAsync(Url(p), new SaisiePhaseDto("Z"))).StatusCode.Should().Be(HttpStatusCode.Created);
        (await Client(f, "delegS").PostAsJsonAsync(Url(p), new SaisiePhaseDto("Y"))).StatusCode.Should().Be(HttpStatusCode.Created);
    }

    [Fact]
    public async Task Livrables_crud_dans_la_phase()
    {
        await using var f = Fabrique();
        var p = await ProjetEnCoursAsync(f);
        var chef = Client(f, "chefS");
        var phase = await CreerAsync(chef, p, "A");

        var r = await chef.PostAsJsonAsync(Url(p, $"phases/{phase.Id}/livrables"), new SaisieLivrableDto("Cahier des charges"));
        r.StatusCode.Should().Be(HttpStatusCode.Created, await r.Content.ReadAsStringAsync());
        var l = (await r.Content.ReadFromJsonAsync<LivrableDto>())!;
        l.Statut.Should().Be(StatutDeLivrable.AProduire);
        (await chef.PostAsJsonAsync(Url(p, $"phases/{phase.Id}/livrables"), new SaisieLivrableDto(""))).StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var m = await chef.PutAsJsonAsync(Url(p, $"phases/{phase.Id}/livrables/{l.Id}"), new SaisieLivrableDto("CDC v2", Statut: StatutDeLivrable.Livre, Version: l.Version));
        m.StatusCode.Should().Be(HttpStatusCode.OK, await m.Content.ReadAsStringAsync());
        (await ListerAsync(chef, p)).Single().Livrables.Should().ContainSingle(x => x.Libelle == "CDC v2" && x.Statut == StatutDeLivrable.Livre);

        (await chef.DeleteAsync(Url(p, $"phases/{phase.Id}/livrables/{l.Id}"))).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await ListerAsync(chef, p)).Single().Livrables.Should().BeEmpty();
        (await chef.DeleteAsync(Url(p, $"phases/{phase.Id}/livrables/{l.Id}"))).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
