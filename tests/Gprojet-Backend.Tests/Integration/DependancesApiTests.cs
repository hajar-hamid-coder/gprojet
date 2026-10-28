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
/// Dépendances, cycles et démarrage contrôlé sur pg-test (P6-T05, H-097). D1 (dir) → V1 (chefV) → S1 (chefS ; a1 membre, a2 observateur).
/// Projets créés par le directeur, affectés à V1 puis S1 : EN_COURS, mode d'ordonnancement BLOQUANT par défaut.
/// </summary>
[Collection(PgTestGroupe.Nom)]
[Trait("Category", "Integration")]
public sealed class DependancesApiTests(PgTestFixture pg) : IAsyncLifetime
{
    private static readonly DateOnly Aujourdhui = DateOnly.FromDateTime(DateTime.UtcNow);
    private readonly string _sfx = Guid.NewGuid().ToString("N")[..8];
    private readonly Dictionary<string, Guid> _ids = [];
    private Guid _dev;

    private Guid Id(string cle) => _ids[cle];

    private string Mat(string agent) => agent + _sfx;

    public async Task InitializeAsync()
    {
        string[] agents = ["dir", "chefV", "chefS", "a1", "a2"];
        foreach (var k in agents.Concat(["D1", "V1", "S1"]))
        {
            _ids[k] = Guid.CreateVersion7();
        }

        string N(string k) => Id(k).ToString("N");
        var entites = new (string Cle, string Niveau, string? Parent, string Chemin, string Chef)[]
        {
            ("D1", "DIRECTION", null, N("D1"), "dir"),
            ("V1", "DIVISION", "D1", $"{N("D1")}.{N("V1")}", "chefV"),
            ("S1", "SERVICE", "V1", $"{N("D1")}.{N("V1")}.{N("S1")}", "chefS"),
        };
        var sql = string.Concat(entites.Select(e =>
            $"INSERT INTO org.entite_organisationnelle (id, code, libelle, niveau, parent_id, chemin) VALUES ('{Id(e.Cle)}', '{e.Cle}{_sfx}', 'E {e.Cle}', '{e.Niveau}', {(e.Parent is null ? "NULL" : $"'{Id(e.Parent)}'")}, '{e.Chemin}');\n"));
        var rattachement = entites.ToDictionary(e => e.Chef, e => e.Cle);
        rattachement["a1"] = rattachement["a2"] = "S1";
        sql += string.Concat(agents.Select(a =>
            $"INSERT INTO org.agent (id, matricule, nom, prenom, email, entite_id, actif) VALUES ('{Id(a)}', '{Mat(a)}', 'Nom{a}', 'Prenom', '{a}{_sfx}@x.ma', '{Id(rattachement[a])}', true);\n" +
            $"INSERT INTO org.rattachement (agent_id, entite_id, date_debut) VALUES ('{Id(a)}', '{Id(rattachement[a])}', '{Aujourdhui.AddDays(-30):yyyy-MM-dd}');\n"));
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

    private static string Url(Guid projet, string suite) => $"/api/projets/{projet}/{suite}";

    /// <summary>Projet EN_COURS porté par S1 avec une phase et les tâches demandées (titres = clés du dictionnaire rendu).</summary>
    private async Task<(Guid Projet, Dictionary<string, Guid> Taches)> ProjetAsync(WebApplicationFactory<Program> f, params string[] titres)
    {
        var r = await Client(f, "dir").PostAsJsonAsync("/api/projets", new CreerProjetDto("Projet dépendances", _dev));
        r.StatusCode.Should().Be(HttpStatusCode.Created, await r.Content.ReadAsStringAsync());
        var p = (await r.Content.ReadFromJsonAsync<ProjetDto>())!.Id;
        await Affecter(f, "dir", p, "V1", "chefV");
        await Affecter(f, "chefV", p, "S1", "chefS");
        var chef = Client(f, "chefS");
        foreach (var (agent, role) in new[] { ("a1", RoleDeProjet.Membre), ("a2", RoleDeProjet.Observateur) })
        {
            (await chef.PostAsJsonAsync(Url(p, "membres"), new AjouterMembreDto(Id(agent), role))).StatusCode.Should().Be(HttpStatusCode.Created);
        }

        await Executer($"UPDATE planif.phase SET est_supprime = true WHERE projet_id = '{p}'");
        var ph = await chef.PostAsJsonAsync(Url(p, "phases"), new SaisiePhaseDto("Réalisation"));
        ph.StatusCode.Should().Be(HttpStatusCode.Created, await ph.Content.ReadAsStringAsync());
        var phaseId = (await ph.Content.ReadFromJsonAsync<PhaseDto>())!.Id;
        var taches = new Dictionary<string, Guid>();
        foreach (var t in titres)
        {
            var rt = await chef.PostAsJsonAsync(Url(p, "taches"), new SaisieTacheDto(t, phaseId));
            rt.StatusCode.Should().Be(HttpStatusCode.Created, await rt.Content.ReadAsStringAsync());
            taches[t] = (await rt.Content.ReadFromJsonAsync<TacheDto>())!.Id;
        }

        return (p, taches);
    }

    private async Task Affecter(WebApplicationFactory<Program> f, string acteur, Guid p, string cible, string accepteur)
    {
        var r = await Client(f, acteur).PostAsJsonAsync($"/api/projets/{p}/affectations", new AffecterProjetDto(Id(cible)));
        r.StatusCode.Should().Be(HttpStatusCode.Created, await r.Content.ReadAsStringAsync());
        var aff = (await r.Content.ReadFromJsonAsync<AffectationDto>())!;
        (await Client(f, accepteur).PostAsync($"/api/projets/{p}/affectations/{aff.Id}/acceptation", null)).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    private static async Task<DependanceDto> LierAsync(HttpClient c, Guid p, Guid pred, Guid succ, TypeDeLien type = TypeDeLien.FinDebut)
    {
        var r = await c.PostAsJsonAsync(Url(p, "dependances"), new SaisieDependanceDto(pred, succ, type));
        r.StatusCode.Should().Be(HttpStatusCode.Created, await r.Content.ReadAsStringAsync());
        return (await r.Content.ReadFromJsonAsync<DependanceDto>())!;
    }

    private async Task<uint> VersionAsync(Guid tache) => uint.Parse((await ScalarAsync($"SELECT xmin::text FROM planif.tache WHERE id = '{tache}'"))!, CultureInfo.InvariantCulture);

    private Task<string?> StatutAsync(Guid tache) =>
        ScalarAsync($"SELECT s.code FROM planif.tache t JOIN planif.statut_workflow s ON s.id = t.statut_id WHERE t.id = '{tache}'");

    private Task Terminer(Guid tache) => Executer($"""
        UPDATE planif.tache SET statut_id = (SELECT s.id FROM planif.statut_workflow s JOIN planif.workflow w ON w.id = s.workflow_id
          WHERE w.code = 'WF_TACHE' AND s.code = 'TERMINEE') WHERE id = '{tache}'
        """);

    private async Task<HttpResponseMessage> DemarrerAsync(HttpClient c, Guid p, Guid tache, string? justification = null) =>
        await c.PostAsJsonAsync(Url(p, $"taches/{tache}/demarrage"), new DemarrerTacheDto(await VersionAsync(tache), justification));

    [Fact]
    public async Task A_B_C_puis_C_vers_A_refuse_cycle_422_et_controles_de_saisie()
    {
        await using var f = Fabrique();
        var (p, t) = await ProjetAsync(f, "A", "B", "C");
        var chef = Client(f, "chefS");
        var ab = await LierAsync(chef, p, t["A"], t["B"]);
        await LierAsync(chef, p, t["B"], t["C"], TypeDeLien.DebutDebut);

        var cycle = await chef.PostAsJsonAsync(Url(p, "dependances"), new SaisieDependanceDto(t["C"], t["A"], TypeDeLien.FinFin));
        cycle.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await cycle.Content.ReadAsStringAsync()).Should().Contain("cycle").And.Contain("1.3 → 1.1 → 1.2 → 1.3");
        (await chef.PostAsJsonAsync(Url(p, "dependances"), new SaisieDependanceDto(t["B"], t["A"]))).StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await chef.PostAsJsonAsync(Url(p, "dependances"), new SaisieDependanceDto(t["A"], t["A"]))).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await chef.PostAsJsonAsync(Url(p, "dependances"), new SaisieDependanceDto(t["A"], t["B"], TypeDeLien.DebutDebut))).StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await chef.PostAsJsonAsync(Url(p, "dependances"), new SaisieDependanceDto(t["A"], Guid.NewGuid()))).StatusCode.Should().Be(HttpStatusCode.NotFound);

        // Tâche d'un autre projet : introuvable dans celui-ci.
        var (_, autre) = await ProjetAsync(f, "X");
        (await chef.PostAsJsonAsync(Url(p, "dependances"), new SaisieDependanceDto(t["A"], autre["X"]))).StatusCode.Should().Be(HttpStatusCode.NotFound);

        // Modification qui fermerait un cycle (A→B devient C→B alors que B→C existe) : contrôlée aussi ; délai négatif accepté.
        var maj = await chef.PutAsJsonAsync(Url(p, $"dependances/{ab.Id}"), new SaisieDependanceDto(t["C"], t["B"], Version: ab.Version));
        maj.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity, await maj.Content.ReadAsStringAsync());
        var delai = await chef.PutAsJsonAsync(Url(p, $"dependances/{ab.Id}"), new SaisieDependanceDto(t["A"], t["B"], TypeDeLien.FinDebut, -1.5m, ab.Version));
        delai.StatusCode.Should().Be(HttpStatusCode.OK, await delai.Content.ReadAsStringAsync());
        (await delai.Content.ReadFromJsonAsync<DependanceDto>())!.DelaiJ.Should().Be(-1.5m);
        (await chef.PutAsJsonAsync(Url(p, $"dependances/{ab.Id}"), new SaisieDependanceDto(t["A"], t["B"], Version: ab.Version))).StatusCode.Should().Be(HttpStatusCode.Conflict);

        // Sans A→B, C→A ne ferme plus de cycle.
        (await chef.DeleteAsync(Url(p, $"dependances/{ab.Id}"))).StatusCode.Should().Be(HttpStatusCode.NoContent);
        await LierAsync(chef, p, t["C"], t["A"]);
        (await chef.GetFromJsonAsync<List<DependanceDto>>(Url(p, "dependances")))!.Select(d => (d.PredecesseurId, d.SuccesseurId))
            .Should().BeEquivalentTo([(t["B"], t["C"]), (t["C"], t["A"])]);

        // Observateur : lecture seule.
        (await Client(f, "a2").GetAsync(Url(p, "dependances"))).StatusCode.Should().Be(HttpStatusCode.OK);
        (await Client(f, "a2").PostAsJsonAsync(Url(p, "dependances"), new SaisieDependanceDto(t["A"], t["B"]))).StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Mode_bloquant_refuse_de_demarrer_B_avant_A()
    {
        await using var f = Fabrique();
        var (p, t) = await ProjetAsync(f, "A", "B", "C", "D");
        var a1 = Client(f, "a1");
        await LierAsync(a1, p, t["A"], t["B"]);
        await LierAsync(a1, p, t["A"], t["C"], TypeDeLien.DebutDebut);
        await LierAsync(a1, p, t["A"], t["D"], TypeDeLien.FinFin);

        var refus = await DemarrerAsync(a1, p, t["B"], "Je justifie quand même");
        refus.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await refus.Content.ReadAsStringAsync()).Should().Contain("bloquant").And.Contain("1.1");
        (await DemarrerAsync(a1, p, t["C"])).StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await StatutAsync(t["B"])).Should().Be("A_FAIRE");

        // FF : ne contraint que la fin de D.
        (await DemarrerAsync(a1, p, t["D"])).StatusCode.Should().Be(HttpStatusCode.OK);

        var demarrageA = await DemarrerAsync(a1, p, t["A"]);
        demarrageA.StatusCode.Should().Be(HttpStatusCode.OK, await demarrageA.Content.ReadAsStringAsync());
        (await StatutAsync(t["A"])).Should().Be("EN_COURS");
        (await ScalarAsync($"SELECT date_debut_reelle IS NOT NULL FROM planif.tache WHERE id = '{t["A"]}'")).Should().Be("True");
        (await DemarrerAsync(a1, p, t["A"])).StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity, "déjà démarrée");

        // DD satisfaite dès que A a démarré ; FD seulement quand A est terminée.
        (await DemarrerAsync(a1, p, t["C"])).StatusCode.Should().Be(HttpStatusCode.OK);
        (await DemarrerAsync(a1, p, t["B"])).StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        await Terminer(t["A"]);
        (await DemarrerAsync(a1, p, t["B"])).StatusCode.Should().Be(HttpStatusCode.OK);
        (await ScalarAsync($"SELECT count(*) FROM planif.derogation_ordre WHERE tache_id IN ('{t["B"]}', '{t["C"]}')")).Should().Be("0");

        // Observateur : pas de démarrage ; version périmée : 409.
        (await DemarrerAsync(Client(f, "a2"), p, t["D"])).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        var (p2, t2) = await ProjetAsync(f, "E");
        (await a1.PostAsJsonAsync(Url(p2, $"taches/{t2["E"]}/demarrage"), new DemarrerTacheDto(1))).StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Mode_souple_exige_une_justification_et_enregistre_la_derogation()
    {
        await using var f = Fabrique();
        var (p, t) = await ProjetAsync(f, "A", "B");
        await Executer($"UPDATE projet.projet SET mode_ordonnancement = 'SOUPLE' WHERE id = '{p}'");
        var a1 = Client(f, "a1");
        await LierAsync(a1, p, t["A"], t["B"]);

        (await DemarrerAsync(a1, p, t["B"])).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await DemarrerAsync(a1, p, t["B"], "   ")).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await StatutAsync(t["B"])).Should().Be("A_FAIRE");

        var ok = await DemarrerAsync(a1, p, t["B"], "  Urgence de mise en production  ");
        ok.StatusCode.Should().Be(HttpStatusCode.OK, await ok.Content.ReadAsStringAsync());
        (await ok.Content.ReadFromJsonAsync<TacheDto>())!.StatutId.Should().NotBeEmpty();
        (await StatutAsync(t["B"])).Should().Be("EN_COURS");

        var derogations = (await Client(f, "a2").GetFromJsonAsync<List<DerogationDto>>(Url(p, $"taches/{t["B"]}/derogations")))!;
        derogations.Should().ContainSingle();
        var d = derogations[0];
        (d.TacheId, d.PredecesseurId, d.AgentId, d.Justification).Should().Be((t["B"], t["A"], Id("a1"), "Urgence de mise en production"));
        d.DateDerogation.Should().BeCloseTo(DateTimeOffset.UtcNow, TimeSpan.FromMinutes(1));
        (await Client(f, "a1").GetAsync(Url(p, $"taches/{Guid.NewGuid()}/derogations"))).StatusCode.Should().Be(HttpStatusCode.NotFound);

        // Prédécesseur prêt : pas de justification exigée, pas de dérogation.
        await Executer($"UPDATE planif.dependance_tache SET est_supprime = true WHERE successeur_id = '{t["B"]}'");
        await LierAsync(a1, p, t["B"], t["A"], TypeDeLien.DebutDebut);
        (await DemarrerAsync(a1, p, t["A"])).StatusCode.Should().Be(HttpStatusCode.OK);
        (await a1.GetFromJsonAsync<List<DerogationDto>>(Url(p, $"taches/{t["A"]}/derogations")))!.Should().BeEmpty();
    }
}
