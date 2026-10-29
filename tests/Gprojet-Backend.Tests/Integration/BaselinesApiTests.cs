using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Gprojet.Backend.Contracts.Planification;
using Gprojet.Backend.Contracts.Projets;
using Gprojet.Backend.Infrastructure.Authentification;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Hosting;
using Npgsql;

namespace Gprojet.Backend.Tests.Integration;

/// <summary>
/// Baselines sur pg-test (P6-T09, H-105). Même réseau que le planning (P6-T06) : D1 (dir) → V1 (chefV) → S1 (chefS ; a1 membre, a2 observateur).
/// Début lundi 5 mars 2091, mardi 13 mars 2091 férié, 8 h par jour. Index des jours ouvrés : 5 → 0, 6 → 1, 7 → 2, 8 → 3, 9 → 4, 12 → 5,
/// 14 → 6, 15 → 7. A 16 h, B 16 h après A, C 8 h après B, D 8 h après A (a1, absent le 7).
/// </summary>
[Collection(PgTestGroupe.Nom)]
[Trait("Category", "Integration")]
public sealed class BaselinesApiTests(PgTestFixture pg) : IAsyncLifetime
{
    private static readonly DateOnly Aujourdhui = DateOnly.FromDateTime(DateTime.UtcNow);
    private static readonly DateOnly Debut = new(2091, 3, 5);
    private static readonly DateOnly Ferie = new(2091, 3, 13);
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
        sql += $"INSERT INTO org.jour_ferie (date_ferie, libelle) SELECT '{Ferie:yyyy-MM-dd}', 'Férié de test' WHERE NOT EXISTS (SELECT 1 FROM org.jour_ferie WHERE date_ferie = '{Ferie:yyyy-MM-dd}' AND NOT est_supprime);\n";
        sql += $"INSERT INTO org.absence (agent_id, date_debut, date_fin, type) VALUES ('{Id("a1")}', '2091-03-07', '2091-03-07', 'CONGE');\n";
        await Executer(sql);
        _dev = Guid.Parse((await ScalarAsync("SELECT id FROM projet.type_projet WHERE code = 'DEV' AND NOT est_supprime"))!);
    }

    public Task DisposeAsync() => Executer($"DELETE FROM org.jour_ferie WHERE date_ferie = '{Ferie:yyyy-MM-dd}'");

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

    private async Task<(Guid Projet, Dictionary<string, Guid> Taches)> ProjetAsync(WebApplicationFactory<Program> f)
    {
        var r = await Client(f, "dir").PostAsJsonAsync("/api/projets", new CreerProjetDto("Projet baselines", _dev));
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
        _ids["phase"] = (await ph.Content.ReadFromJsonAsync<PhaseDto>())!.Id;
        var taches = new Dictionary<string, Guid>();
        foreach (var (titre, heures, responsable) in new[] { ("A", 16m, (Guid?)null), ("B", 16m, null), ("C", 8m, null), ("D", 8m, Id("a1")) })
        {
            var rt = await chef.PostAsJsonAsync(Url(p, "taches"), new SaisieTacheDto(titre, Id("phase"), ResponsableId: responsable, ChargeEstimeeH: heures));
            rt.StatusCode.Should().Be(HttpStatusCode.Created, await rt.Content.ReadAsStringAsync());
            taches[titre] = (await rt.Content.ReadFromJsonAsync<TacheDto>())!.Id;
        }

        foreach (var (pred, succ) in new[] { ("A", "B"), ("B", "C"), ("A", "D") })
        {
            var rd = await chef.PostAsJsonAsync(Url(p, "dependances"), new SaisieDependanceDto(taches[pred], taches[succ]));
            rd.StatusCode.Should().Be(HttpStatusCode.Created, await rd.Content.ReadAsStringAsync());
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

    private static async Task<BaselineDto> CreerAsync(HttpClient client, Guid p, string libelle)
    {
        var r = await client.PostAsJsonAsync(Url(p, "baselines"), new SaisieBaselineDto(libelle));
        r.StatusCode.Should().Be(HttpStatusCode.Created, await r.Content.ReadAsStringAsync());
        return (await r.Content.ReadFromJsonAsync<BaselineDto>())!;
    }

    private static async Task<ComparaisonBaselineDto> ComparerAsync(HttpClient client, Guid p, Guid baseline)
    {
        var r = await client.GetAsync(Url(p, $"baselines/{baseline}/comparaison"));
        r.StatusCode.Should().Be(HttpStatusCode.OK, await r.Content.ReadAsStringAsync());
        return (await r.Content.ReadFromJsonAsync<ComparaisonBaselineDto>())!;
    }

    private static void Verifier(LigneComparaisonDto l, EtatDeComparaison etat, int? debut, int? fin, decimal? charge)
    {
        l.Etat.Should().Be(etat, l.Libelle);
        l.EcartDebutJ.Should().Be(debut, l.Libelle);
        l.EcartFinJ.Should().Be(fin, l.Libelle);
        l.EcartChargeH.Should().Be(charge, l.Libelle);
    }

    [Fact]
    public async Task Deux_baselines_coexistent_et_la_comparaison_donne_l_ecart_exact_par_tache_apres_glissement()
    {
        using var f = Fabrique();
        var (p, t) = await ProjetAsync(f);
        var chef = Client(f, "chefS");

        // Planning non calculé (projet sans date de début) : 422.
        (await chef.PostAsJsonAsync(Url(p, "baselines"), new SaisieBaselineDto("Trop tôt"))).StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        await Executer($"UPDATE projet.projet SET date_debut_prevue = '{Debut:yyyy-MM-dd}' WHERE id = '{p}'");
        (await chef.PostAsync(Url(p, "planning/recalcul"), null)).StatusCode.Should().Be(HttpStatusCode.OK);

        // Libellé vide : 400 ; observateur : 403 (droit d'écriture du suivi) ; lecture ouverte à l'observateur.
        (await chef.PostAsJsonAsync(Url(p, "baselines"), new SaisieBaselineDto(" "))).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await Client(f, "a2").PostAsJsonAsync(Url(p, "baselines"), new SaisieBaselineDto("Interdite"))).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await Client(f, "a2").GetAsync(Url(p, "baselines"))).StatusCode.Should().Be(HttpStatusCode.OK);

        // Baseline 1 : A 5–6 (16 h) ; B 7–8 (16 h) ; C 9–9 (8 h) ; D 8–8 (8 h).
        var b1 = await CreerAsync(chef, p, "Référence");
        b1.Libelle.Should().Be("Référence");
        b1.CreePar.Should().Be(Id("chefS"));

        // Glissement : B passe à 40 h → B 7–14, C 15–15 (voir PlanningApiTests) ; D inchangée.
        var version = (await chef.GetFromJsonAsync<List<TacheDto>>(Url(p, "taches")))!.Single(x => x.Id == t["B"]).Version;
        (await chef.PutAsJsonAsync(Url(p, $"taches/{t["B"]}"), new SaisieTacheDto("B", ChargeEstimeeH: 40m, Version: version))).StatusCode.Should().Be(HttpStatusCode.OK);
        var b2 = await CreerAsync(chef, p, "Après glissement");

        var liste = (await chef.GetFromJsonAsync<List<BaselineDto>>(Url(p, "baselines")))!;
        liste.Select(b => b.Id).Should().Equal(b2.Id, b1.Id);

        // Baseline 1 contre le planning actuel : B début 7 → 7 = 0, fin 8 → 14 = index 3 → 6 = +3, charge +24 ; C début 9 → 15 et fin 9 → 15 =
        // index 4 → 7 = +3 chacun, charge 0 ; A et D inchangées. Phase : début 0, fin max 9 → 15 = +3, charge 48 → 72 = +24.
        var c1 = await ComparerAsync(chef, p, b1.Id);
        c1.Baseline.Id.Should().Be(b1.Id);
        var l1 = c1.Taches.ToDictionary(x => x.Libelle);
        Verifier(l1["A"], EtatDeComparaison.Presente, 0, 0, 0m);
        Verifier(l1["B"], EtatDeComparaison.Presente, 0, 3, 24m);
        Verifier(l1["C"], EtatDeComparaison.Presente, 3, 3, 0m);
        Verifier(l1["D"], EtatDeComparaison.Presente, 0, 0, 0m);
        l1["B"].Baseline.Should().Be(new PhotoPlanningDto(new DateOnly(2091, 3, 7), new DateOnly(2091, 3, 8), 16m));
        l1["B"].Prevu.Should().Be(new PhotoPlanningDto(new DateOnly(2091, 3, 7), new DateOnly(2091, 3, 14), 40m));
        Verifier(c1.Phases.Single(), EtatDeComparaison.Presente, 0, 3, 24m);

        // Baseline 2 : photo prise après le glissement, aucun écart.
        var c2 = await ComparerAsync(chef, p, b2.Id);
        c2.Taches.Should().OnlyContain(x => x.EcartDebutJ == 0 && x.EcartFinJ == 0 && x.EcartChargeH == 0m);
        Verifier(c2.Phases.Single(), EtatDeComparaison.Presente, 0, 0, 0m);

        // Les deux photos restent immuables malgré le glissement et l'autre baseline.
        var d1 = (await chef.GetFromJsonAsync<BaselineDetailDto>(Url(p, $"baselines/{b1.Id}")))!.Taches.ToDictionary(x => x.Titre);
        d1["B"].Should().Be(new BaselineTacheDto(t["B"], d1["B"].CodeWbs, "B", new DateOnly(2091, 3, 7), new DateOnly(2091, 3, 8), 16m));
        var d2 = (await chef.GetFromJsonAsync<BaselineDetailDto>(Url(p, $"baselines/{b2.Id}")))!.Taches.ToDictionary(x => x.Titre);
        (d2["B"].DateFin, d2["B"].ChargeH).Should().Be((new DateOnly(2091, 3, 14), 40m));
        d1.Should().HaveCount(4);

        // Réel : A commencée le 6 (vs 5 : +1) et finie le 7 (vs 6 : +1) ; les autres tâches n'ont pas de fin réelle, donc la phase non plus.
        await Executer($"UPDATE planif.tache SET date_debut_reelle = '2091-03-06', date_fin_reelle = '2091-03-07' WHERE id = '{t["A"]}'");
        var cr = await ComparerAsync(chef, p, b1.Id);
        var a = cr.Taches.Single(x => x.Libelle == "A");
        (a.EcartDebutReelJ, a.EcartFinReelleJ).Should().Be((1, 1));
        cr.Phases.Single().FinReelle.Should().BeNull();

        // Tâche ajoutée depuis la baseline, tâche supprimée depuis : signalées, la photo les ignore / les conserve.
        var ajout = await chef.PostAsJsonAsync(Url(p, "taches"), new SaisieTacheDto("E", Id("phase"), ChargeEstimeeH: 8m));
        ajout.StatusCode.Should().Be(HttpStatusCode.Created, await ajout.Content.ReadAsStringAsync());
        await Executer($"UPDATE planif.tache SET est_supprime = true WHERE id = '{t["D"]}'");
        var ce = (await ComparerAsync(chef, p, b1.Id)).Taches.ToDictionary(x => x.Libelle);
        Verifier(ce["E"], EtatDeComparaison.Ajoutee, null, null, null);
        ce["E"].Baseline.Should().BeNull();
        Verifier(ce["D"], EtatDeComparaison.Supprimee, null, null, null);
        ce["D"].Prevu.Should().BeNull();
        ce["D"].Baseline.Should().Be(new PhotoPlanningDto(new DateOnly(2091, 3, 8), new DateOnly(2091, 3, 8), 8m));

        // Baseline inconnue : 404.
        (await chef.GetAsync(Url(p, $"baselines/{Guid.NewGuid()}/comparaison"))).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
