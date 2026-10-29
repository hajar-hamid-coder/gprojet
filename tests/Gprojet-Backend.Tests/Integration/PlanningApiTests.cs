using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Gprojet.Backend.Common.Evenements;
using Gprojet.Backend.Contracts.Planification;
using Gprojet.Backend.Contracts.Projets;
using Gprojet.Backend.Infrastructure.Authentification;
using Gprojet.Backend.Services.Planification.Evenements;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Gprojet.Backend.Tests.Integration;

/// <summary>
/// Planning par le chemin critique sur pg-test (P6-T06, H-099). D1 (dir) → V1 (chefV) → S1 (chefS ; a1 membre, a2 observateur).
/// Calendrier : lundi 5 mars 2091 = début du projet, mardi 13 mars 2091 férié, 8 h par jour (paramètre de référence).
/// Index des jours ouvrés : 0 lun. 5, 1 mar. 6, 2 mer. 7, 3 jeu. 8, 4 ven. 9, 5 lun. 12, (mar. 13 férié), 6 mer. 14, 7 jeu. 15, 8 ven. 16.
/// </summary>
[Collection(PgTestGroupe.Nom)]
[Trait("Category", "Integration")]
public sealed class PlanningApiTests(PgTestFixture pg) : IAsyncLifetime
{
    private static readonly DateOnly Aujourdhui = DateOnly.FromDateTime(DateTime.UtcNow);
    private static readonly DateOnly Debut = new(2091, 3, 5);
    private static readonly DateOnly Ferie = new(2091, 3, 13);
    private readonly string _sfx = Guid.NewGuid().ToString("N")[..8];
    private readonly Dictionary<string, Guid> _ids = [];
    private readonly CapteurEvenements _capteur = new();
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
        // a1, responsable de D, est absent le mercredi 7 mars.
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
        b.ConfigureServices(s => s.AddSingleton<IGestionnaireEvenement>(_capteur));
    });

    private HttpClient Client(WebApplicationFactory<Program> f, string agent)
    {
        var c = f.CreateClient();
        c.DefaultRequestHeaders.Add(DevAuthHandler.EnTete, Mat(agent));
        return c;
    }

    private static string Url(Guid projet, string suite) => $"/api/projets/{projet}/{suite}";

    /// <summary>
    /// Réseau : A 16 h ; B 16 h après A ; C 8 h après B ; D 8 h après A, responsable a1. Projet EN_COURS porté par S1, sans date de début.
    /// </summary>
    private async Task<(Guid Projet, Dictionary<string, Guid> Taches)> ProjetAsync(WebApplicationFactory<Program> f)
    {
        var r = await Client(f, "dir").PostAsJsonAsync("/api/projets", new CreerProjetDto("Projet planning", _dev));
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
        foreach (var (titre, heures, responsable) in new[] { ("A", 16m, (Guid?)null), ("B", 16m, null), ("C", 8m, null), ("D", 8m, Id("a1")) })
        {
            var rt = await chef.PostAsJsonAsync(Url(p, "taches"), new SaisieTacheDto(titre, phaseId, ResponsableId: responsable, ChargeEstimeeH: heures));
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

    private static async Task<Dictionary<string, PlanningTacheDto>> PlanningAsync(HttpResponseMessage r)
    {
        r.StatusCode.Should().Be(HttpStatusCode.OK, await r.Content.ReadAsStringAsync());
        return (await r.Content.ReadFromJsonAsync<List<PlanningTacheDto>>())!.ToDictionary(t => t.Titre);
    }

    private static void Verifier(PlanningTacheDto t, int debut, int fin, decimal margeTotale, decimal margeLibre, bool critique)
    {
        t.DateDebutPrevue.Should().Be(new DateOnly(2091, 3, debut), t.Titre);
        t.DateFinPrevue.Should().Be(new DateOnly(2091, 3, fin), t.Titre);
        t.MargeTotaleJ.Should().Be(margeTotale, t.Titre);
        t.MargeLibreJ.Should().Be(margeLibre, t.Titre);
        t.EstCritique.Should().Be(critique, t.Titre);
    }

    [Fact]
    public async Task Recalcul_puis_glissement_de_3_jours_d_une_tache_critique_repousse_la_fin_de_3_jours_ouvres()
    {
        using var f = Fabrique();
        var (p, t) = await ProjetAsync(f);
        var chef = Client(f, "chefS");

        // Sans date de début, le recalcul est refusé (422) et les écritures ne calculent rien.
        (await chef.PostAsync(Url(p, "planning/recalcul"), null)).StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        await Executer($"UPDATE projet.projet SET date_debut_prevue = '{Debut:yyyy-MM-dd}' WHERE id = '{p}'");

        // Un observateur ne recalcule pas (403) ; un agent hors projet ne le voit pas (404, couvert aussi par l'anti-fuite).
        (await Client(f, "a2").PostAsync(Url(p, "planning/recalcul"), null)).StatusCode.Should().Be(HttpStatusCode.Forbidden);

        // A [0,2) lun. 5 – mar. 6 ; B [2,4) mer. 7 – jeu. 8 ; C [4,5) ven. 9 ; D : ES 2 mais a1 absent mercredi → [3,4) jeu. 8.
        // Fin 5 ; D : LS = 4, MT 1, ML = 5 − 4 = 1. Chemin critique A-B-C.
        var plan = await PlanningAsync(await chef.PostAsync(Url(p, "planning/recalcul"), null));
        Verifier(plan["A"], 5, 6, 0, 0, true);
        Verifier(plan["B"], 7, 8, 0, 0, true);
        Verifier(plan["C"], 9, 9, 0, 0, true);
        Verifier(plan["D"], 8, 8, 1, 1, false);
        _capteur.Evenements.OfType<FinProjetGlissee>().Should().BeEmpty("la première planification n'est pas un glissement");

        // Glissement : B passe de 2 à 5 jours (16 h → 40 h). Recalcul en cascade à l'écriture : B [2,7) mer. 7 – mer. 14 (le mardi 13
        // est férié) ; C [7,8) jeu. 15. Fin : ven. 9 → jeu. 15 = +3 jours ouvrés (lun. 12, mer. 14, jeu. 15) malgré 6 jours calendaires.
        var version = (await chef.GetFromJsonAsync<List<TacheDto>>(Url(p, "taches")))!.Single(x => x.Id == t["B"]).Version;
        var maj = await chef.PutAsJsonAsync(Url(p, $"taches/{t["B"]}"), new SaisieTacheDto("B", ChargeEstimeeH: 40m, Version: version));
        maj.StatusCode.Should().Be(HttpStatusCode.OK, await maj.Content.ReadAsStringAsync());
        (await maj.Content.ReadFromJsonAsync<TacheDto>())!.DateFinPrevue.Should().Be(new DateOnly(2091, 3, 14));

        plan = await PlanningAsync(await chef.GetAsync(Url(p, "planning")));
        Verifier(plan["B"], 7, 14, 0, 0, true);
        Verifier(plan["C"], 15, 15, 0, 0, true);
        Verifier(plan["D"], 8, 8, 4, 4, false);
        plan.Values.Max(x => x.DateFinPrevue).Should().Be(new DateOnly(2091, 3, 15));
        var chefProjet = await ScalarAsync($"SELECT chef_projet_id FROM projet.projet WHERE id = '{p}'");
        _capteur.Evenements.OfType<FinProjetGlissee>().Should().ContainSingle().Which.Should().Be(
            new FinProjetGlissee(p, string.IsNullOrEmpty(chefProjet) ? null : Guid.Parse(chefProjet), new DateOnly(2091, 3, 9), new DateOnly(2091, 3, 15), 3, Id("chefS")));

        decimal.Parse((await ScalarAsync($"SELECT marge_totale_j::text FROM planif.tache WHERE id = '{t["D"]}'"))!, CultureInfo.InvariantCulture).Should().Be(4m);
    }

    /// <summary>
    /// Contrat du Gantt (P6-T11, H-005) : une barre déplacée envoie le PUT complet de la tâche avec ses nouvelles dates prévues et sa
    /// version ; le recalcul en cascade la recale sur le réseau (pas de contrainte de date imposée) et le planning relu le reflète.
    /// </summary>
    [Fact]
    public async Task Deplacer_une_barre_du_gantt_envoie_les_dates_puis_le_planning_relu_est_recale_par_le_chemin_critique()
    {
        using var f = Fabrique();
        var (p, t) = await ProjetAsync(f);
        var chef = Client(f, "chefS");
        await Executer($"UPDATE projet.projet SET date_debut_prevue = '{Debut:yyyy-MM-dd}' WHERE id = '{p}'");
        await PlanningAsync(await chef.PostAsync(Url(p, "planning/recalcul"), null));

        // C (critique, ven. 9) glissée au lundi 19 – mardi 20 : enregistrée puis recalée au ven. 9 par le CPM.
        var c = (await chef.GetFromJsonAsync<List<TacheDto>>(Url(p, "taches")))!.Single(x => x.Id == t["C"]);
        var saisie = new SaisieTacheDto(c.Titre, DateDebutPrevue: new DateOnly(2091, 3, 19), DateFinPrevue: new DateOnly(2091, 3, 20),
            ChargeEstimeeH: c.ChargeEstimeeH, Version: c.Version);
        var maj = await chef.PutAsJsonAsync(Url(p, $"taches/{c.Id}"), saisie);
        maj.StatusCode.Should().Be(HttpStatusCode.OK, await maj.Content.ReadAsStringAsync());
        var plan = await PlanningAsync(await chef.GetAsync(Url(p, "planning")));
        Verifier(plan["C"], 9, 9, 0, 0, true);
        (await chef.GetFromJsonAsync<List<TacheDto>>(Url(p, "taches")))!.Single(x => x.Id == c.Id).Version.Should().NotBe(c.Version);

        // Ancienne version (barre déplacée sur un planning périmé) : 409 ; fin avant début : 400 ; rien n'est écrit.
        (await chef.PutAsJsonAsync(Url(p, $"taches/{c.Id}"), saisie)).StatusCode.Should().Be(HttpStatusCode.Conflict);
        var inversee = saisie with { DateDebutPrevue = new DateOnly(2091, 3, 20), DateFinPrevue = new DateOnly(2091, 3, 19) };
        (await chef.PutAsJsonAsync(Url(p, $"taches/{c.Id}"), inversee)).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        Verifier((await PlanningAsync(await chef.GetAsync(Url(p, "planning"))))["C"], 9, 9, 0, 0, true);
    }

    private sealed class CapteurEvenements : IGestionnaireEvenement
    {
        public List<IEvenementDomaine> Evenements { get; } = [];

        public Task TraiterAsync(IEvenementDomaine evenement, CancellationToken ct = default)
        {
            lock (Evenements)
            {
                Evenements.Add(evenement);
            }

            return Task.CompletedTask;
        }
    }
}
