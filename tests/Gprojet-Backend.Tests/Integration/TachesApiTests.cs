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
/// Tâches sur pg-test (P6-T04, H-095). D1 → V1 (chefV) → S1 (chefS ; a1, a2 ; delegS reçoit le droit d'affecter,
/// delegSans seulement celui de créer), S2 (chefS2 ; b1). Projets créés par le directeur, affectés à V1 puis S1 : EN_COURS.
/// </summary>
[Collection(PgTestGroupe.Nom)]
[Trait("Category", "Integration")]
public sealed class TachesApiTests(PgTestFixture pg) : IAsyncLifetime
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
        var r = await Client(f, "dir").PostAsJsonAsync("/api/projets", new CreerProjetDto("Projet tâches", _dev));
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


    private static async Task<PhaseDto> PhaseAsync(HttpClient c, Guid p, string nom)
    {
        var r = await c.PostAsJsonAsync(Url(p), new SaisiePhaseDto(nom));
        r.StatusCode.Should().Be(HttpStatusCode.Created, await r.Content.ReadAsStringAsync());
        return (await r.Content.ReadFromJsonAsync<PhaseDto>())!;
    }

    private static async Task<TacheDto> TacheAsync(HttpClient c, Guid p, Guid phase, string titre, short? ordre = null)
    {
        var r = await c.PostAsJsonAsync(Url(p, "taches"), new SaisieTacheDto(titre, phase, Ordre: ordre));
        r.StatusCode.Should().Be(HttpStatusCode.Created, await r.Content.ReadAsStringAsync());
        return (await r.Content.ReadFromJsonAsync<TacheDto>())!;
    }

    private static async Task<List<TacheDto>> ListerAsync(HttpClient c, Guid p) => (await c.GetFromJsonAsync<List<TacheDto>>(Url(p, "taches")))!;

    [Fact]
    public async Task Wbs_2_3_apres_deplacement_et_recalcul_quand_les_phases_bougent()
    {
        await using var f = Fabrique();
        var p = await ProjetEnCoursAsync(f);
        var chef = Client(f, "chefS");
        var a = await PhaseAsync(chef, p, "A");
        var b = await PhaseAsync(chef, p, "B");
        var t1 = await TacheAsync(chef, p, a.Id, "t1");
        await TacheAsync(chef, p, a.Id, "t2");
        await TacheAsync(chef, p, b.Id, "u1");
        await TacheAsync(chef, p, b.Id, "u2");
        t1.CodeWbs.Should().Be("1.1");

        var r = await chef.PutAsJsonAsync(Url(p, $"taches/{t1.Id}/ordre"), new DeplacerTacheDto(3, b.Id));
        r.StatusCode.Should().Be(HttpStatusCode.OK, await r.Content.ReadAsStringAsync());
        var liste = (await r.Content.ReadFromJsonAsync<List<TacheDto>>())!;
        liste.Select(x => (x.Titre, x.CodeWbs)).Should().Equal(("t2", "1.1"), ("u1", "2.1"), ("u2", "2.2"), ("t1", "2.3"));

        // Phase B passe en tête : les codes suivent l'ordre des phases.
        (await chef.PutAsJsonAsync(Url(p, $"phases/{b.Id}/ordre"), new DeplacerPhaseDto(1))).StatusCode.Should().Be(HttpStatusCode.OK);
        (await ListerAsync(chef, p)).Select(x => (x.Titre, x.CodeWbs)).Should().Equal(("u1", "1.1"), ("u2", "1.2"), ("t1", "1.3"), ("t2", "2.1"));

        // Déplacement dans la même phase et suppression : ordres 1..n.
        (await chef.PutAsJsonAsync(Url(p, $"taches/{t1.Id}/ordre"), new DeplacerTacheDto(1))).StatusCode.Should().Be(HttpStatusCode.OK);
        (await chef.PutAsJsonAsync(Url(p, $"taches/{t1.Id}/ordre"), new DeplacerTacheDto(0))).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await ListerAsync(chef, p)).Select(x => (x.Titre, x.CodeWbs)).Should().Equal(("t1", "1.1"), ("u1", "1.2"), ("u2", "1.3"), ("t2", "2.1"));
        (await chef.DeleteAsync(Url(p, $"taches/{t1.Id}"))).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await ListerAsync(chef, p)).Select(x => (x.Titre, x.CodeWbs)).Should().Equal(("u1", "1.1"), ("u2", "1.2"), ("t2", "2.1"));
        (await chef.DeleteAsync(Url(p, $"taches/{t1.Id}"))).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Estimation_pert_4_6_14_donne_7_heures_et_validations()
    {
        await using var f = Fabrique();
        var p = await ProjetEnCoursAsync(f);
        var chef = Client(f, "chefS");
        var ph = await PhaseAsync(chef, p, "A");

        var r = await chef.PostAsJsonAsync(Url(p, "taches"), new SaisieTacheDto("Estimée", ph.Id, ChargeOptimisteH: 4m, ChargeProbableH: 6m, ChargePessimisteH: 14m));
        r.StatusCode.Should().Be(HttpStatusCode.Created, await r.Content.ReadAsStringAsync());
        var t = (await r.Content.ReadFromJsonAsync<TacheDto>())!;
        (t.ChargeEstimeeH, t.ChargeOptimisteH, t.ChargePessimisteH, t.ResteAFaireH).Should().Be((7m, 4m, 14m, 7m));

        var maj = await chef.PutAsJsonAsync(Url(p, $"taches/{t.Id}"), new SaisieTacheDto("Estimée", ChargeEstimeeH: 10m, Version: t.Version));
        maj.StatusCode.Should().Be(HttpStatusCode.OK, await maj.Content.ReadAsStringAsync());
        var apres = (await maj.Content.ReadFromJsonAsync<TacheDto>())!;
        (apres.ChargeEstimeeH, apres.ChargeOptimisteH).Should().Be((10m, null));
        (await chef.PutAsJsonAsync(Url(p, $"taches/{t.Id}"), new SaisieTacheDto("X", Version: t.Version))).StatusCode.Should().Be(HttpStatusCode.Conflict);

        foreach (var invalide in new[]
        {
            new SaisieTacheDto("X", ph.Id, ChargeOptimisteH: 8m, ChargeProbableH: 6m, ChargePessimisteH: 14m),
            new SaisieTacheDto("X", ph.Id, ChargeOptimisteH: 4m),
            new SaisieTacheDto("X", ph.Id, EstRecurrente: true),
            new SaisieTacheDto("", ph.Id),
            new SaisieTacheDto("X", null),
            new SaisieTacheDto("X", ph.Id, DateDebutPrevue: new DateOnly(2027, 5, 2), DateFinPrevue: new DateOnly(2027, 5, 1)),
        })
        {
            (await chef.PostAsJsonAsync(Url(p, "taches"), invalide)).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }

        (await chef.PostAsJsonAsync(Url(p, "taches"), new SaisieTacheDto("X", Guid.NewGuid()))).StatusCode.Should().Be(HttpStatusCode.NotFound);
        var rec = await chef.PostAsJsonAsync(Url(p, "taches"), new SaisieTacheDto("Hebdo", ph.Id, EstRecurrente: true, RegleRecurrence: "FREQ=WEEKLY;BYDAY=MO", ModeExecution: ModeDExecution.Parallele));
        rec.StatusCode.Should().Be(HttpStatusCode.Created, await rec.Content.ReadAsStringAsync());
        (await rec.Content.ReadFromJsonAsync<TacheDto>())!.RegleRecurrence.Should().Be("FREQ=WEEKLY;BYDAY=MO");
        (await ListerAsync(chef, p)).Should().HaveCount(2);
    }

    [Fact]
    public async Task Responsable_non_membre_ou_observateur_400_membre_201()
    {
        await using var f = Fabrique();
        var p = await ProjetEnCoursAsync(f);
        var chef = Client(f, "chefS");
        var ph = await PhaseAsync(chef, p, "A");

        (await chef.PostAsJsonAsync(Url(p, "taches"), new SaisieTacheDto("T", ph.Id, ResponsableId: Id("a3")))).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await chef.PostAsJsonAsync(Url(p, "taches"), new SaisieTacheDto("T", ph.Id, ResponsableId: Id("a2")))).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await ListerAsync(chef, p)).Should().BeEmpty();

        var ok = await chef.PostAsJsonAsync(Url(p, "taches"), new SaisieTacheDto("T", ph.Id, ResponsableId: Id("a1")));
        ok.StatusCode.Should().Be(HttpStatusCode.Created, await ok.Content.ReadAsStringAsync());
        var t = (await ok.Content.ReadFromJsonAsync<TacheDto>())!;
        t.ResponsableId.Should().Be(Id("a1"));
        (await chef.PutAsJsonAsync(Url(p, $"taches/{t.Id}"), new SaisieTacheDto("T", ResponsableId: Id("a3"), Version: t.Version))).StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Suppression_refusee_409_si_dependance_droits_et_creations_paralleles()
    {
        await using var f = Fabrique();
        var p = await ProjetEnCoursAsync(f);
        var chef = Client(f, "chefS");
        var ph = await PhaseAsync(chef, p, "A");
        var t1 = await TacheAsync(chef, p, ph.Id, "t1");
        var t2 = await TacheAsync(chef, p, ph.Id, "t2");
        await Executer($"INSERT INTO planif.dependance_tache (predecesseur_id, successeur_id) VALUES ('{t1.Id}', '{t2.Id}')");
        (await chef.DeleteAsync(Url(p, $"taches/{t2.Id}"))).StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await ListerAsync(chef, p)).Should().HaveCount(2);

        // Observateur : lecture seule (403) ; autre service : projet invisible (404) ; membre : écrit.
        (await Client(f, "a2").GetAsync(Url(p, "taches"))).StatusCode.Should().Be(HttpStatusCode.OK);
        (await Client(f, "a2").PostAsJsonAsync(Url(p, "taches"), new SaisieTacheDto("Z", ph.Id))).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await Client(f, "b1").GetAsync(Url(p, "taches"))).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await Client(f, "b1").PostAsJsonAsync(Url(p, "taches"), new SaisieTacheDto("Z", ph.Id))).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await Client(f, "a1").PostAsJsonAsync(Url(p, "taches"), new SaisieTacheDto("Z", ph.Id))).StatusCode.Should().Be(HttpStatusCode.Created);

        var creations = Enumerable.Range(0, 8).Select(i => Client(f, "chefS").PostAsJsonAsync(Url(p, "taches"), new SaisieTacheDto($"N{i}", ph.Id, Ordre: i % 2 == 0 ? 1 : null)));
        (await Task.WhenAll(creations)).Should().OnlyContain(r => r.StatusCode == HttpStatusCode.Created);
        var liste = await ListerAsync(chef, p);
        liste.Select(x => (int)x.Ordre).Should().Equal(Enumerable.Range(1, 11));
        liste.Select(x => x.CodeWbs).Should().Equal(Enumerable.Range(1, 11).Select(i => $"1.{i}"));
    }
}
