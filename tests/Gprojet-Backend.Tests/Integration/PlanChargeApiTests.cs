using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Gprojet.Backend.Contracts.Temps;
using Gprojet.Backend.Infrastructure.Authentification;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Npgsql;

namespace Gprojet.Backend.Tests.Integration;

/// <summary>
/// Plan de charge et taux d'occupation (P7-T06, H-122) sur pg-test, 8 h par jour, semaine de 5 jours. Période : lundi 7/03/2095 → vendredi
/// 18/03/2095, soit 10 jours ouvrés dont un férié (mercredi 9/03) = 9 jours ouvrés. D1 (dir) > V1 (chefV) > S1 (chefS ; a1, a2, a3) ;
/// D2 (dir2) à part. Les chefs ont la capacité par défaut (40 h) et aucune charge.
/// <code>
/// capacité (h)  a1 : 40 h/sem, absent jeudi 17/03 : (9 - 1) x 8 = 64          a2 : 20 h/sem : 9 x 4 = 36
///               a3 : capacité 0 = non renseignée, donc 40 h/sem, demi-journée lundi 7/03 : (9 - 0,5) x 8 = 68       chef : 9 x 8 = 72
/// charge projet a1 : T1 36 h sur 7→18/03 (9 j ouvrés, tout dans la période) = 36 ; T2 45 h sur 28/02→11/03 (9 j ouvrés dont 4 dans la
///               période) = 45 x 4 / 9 = 20 ; T5 en mai : hors période = 0 → 56 h
///               a2 : T3 4 h le 14/03 = 4 ; tâche terminée (100 h) ignorée ; tâche sans dates (8 h) exclue et signalée → 4 h
///               a3 : T4 100 h sur 7→18/03 = 100 h
/// hors projet   a1 8 h (VALIDEE ; 6 h de catégorie projet ne comptent pas) · a2 2 h (SOUMISE ; 10 h de brouillon non) · a3 4 h (VERROUILLEE ;
///               5 h REJETEE non)
/// </code>
/// </summary>
[Collection(PgTestGroupe.Nom)]
[Trait("Category", "Integration")]
public sealed class PlanChargeApiTests(PgTestFixture pg) : IAsyncLifetime
{
    private const string Periode = "debut=2095-03-07&fin=2095-03-18";
    private readonly string _sfx = Guid.NewGuid().ToString("N")[..8];
    private readonly Dictionary<string, Guid> _ids = [];

    private Guid Id(string cle) => _ids[cle];

    private string Mat(string agent) => agent + _sfx;

    public async Task InitializeAsync()
    {
        string[] agents = ["dir", "chefV", "chefS", "a1", "a2", "a3", "dir2"];
        string[] autres = ["D1", "V1", "S1", "D2", "type", "P", "Ph", "catP", "catH", "T1", "T2", "T3", "T3b", "T3c", "T4", "T5"];
        foreach (var k in agents.Concat(autres))
        {
            _ids[k] = Guid.CreateVersion7();
        }

        string N(string k) => Id(k).ToString("N");
        var entites = new (string Cle, string Niveau, string? Parent, string Chemin, string Chef)[]
        {
            ("D1", "DIRECTION", null, N("D1"), "dir"),
            ("V1", "DIVISION", "D1", $"{N("D1")}.{N("V1")}", "chefV"),
            ("S1", "SERVICE", "V1", $"{N("D1")}.{N("V1")}.{N("S1")}", "chefS"),
            ("D2", "DIRECTION", null, N("D2"), "dir2"),
        };
        var sql = string.Concat(entites.Select(e =>
            $"INSERT INTO org.entite_organisationnelle (id, code, libelle, niveau, parent_id, chemin) VALUES ('{Id(e.Cle)}', '{e.Cle}{_sfx}', 'E {e.Cle}', '{e.Niveau}', {(e.Parent is null ? "NULL" : $"'{Id(e.Parent)}'")}, '{e.Chemin}');\n"));
        var rattachement = entites.ToDictionary(e => e.Chef, e => e.Cle);
        rattachement["a1"] = rattachement["a2"] = rattachement["a3"] = "S1";
        var capacite = new Dictionary<string, string> { ["a1"] = "40", ["a2"] = "20", ["a3"] = "0" };
        sql += string.Concat(agents.Select(a =>
            $"INSERT INTO org.agent (id, matricule, nom, prenom, email, entite_id, capacite_hebdo_h, actif) VALUES ('{Id(a)}', '{Mat(a)}', 'Nom{a}', 'Prenom', '{a}{_sfx}@x.ma', '{Id(rattachement[a])}', {capacite.GetValueOrDefault(a, "40")}, true);\n" +
            $"INSERT INTO org.rattachement (agent_id, entite_id, date_debut) VALUES ('{Id(a)}', '{Id(rattachement[a])}', '2094-01-01');\n"));
        sql += string.Concat(entites.Select(e => $"UPDATE org.entite_organisationnelle SET responsable_id = '{Id(e.Chef)}' WHERE id = '{Id(e.Cle)}';\n"));
        sql += $"""
            INSERT INTO org.jour_ferie (date_ferie, libelle) VALUES ('2095-03-09', 'Ferie de test') ON CONFLICT DO NOTHING;
            INSERT INTO org.absence (agent_id, date_debut, date_fin, type) VALUES ('{Id("a1")}', '2095-03-17', '2095-03-17', 'CONGE');
            INSERT INTO org.absence (agent_id, date_debut, date_fin, type, demi_journee) VALUES ('{Id("a3")}', '2095-03-07', '2095-03-07', 'AUTRE', true);
            INSERT INTO projet.type_projet (id, code, libelle) VALUES ('{Id("type")}', 'PC{_sfx}', 'T');
            INSERT INTO projet.projet (id, code, intitule, type_projet_id, createur_id, entite_creatrice_id, chemin_entite, statut)
              VALUES ('{Id("P")}', 'PC-{_sfx}', 'Projet', '{Id("type")}', '{Id("dir")}', '{Id("D1")}', '{N("D1")}', 'EN_COURS');
            INSERT INTO planif.phase (id, projet_id, nom, ordre) VALUES ('{Id("Ph")}', '{Id("P")}', 'Phase', 1);
            INSERT INTO temps.categorie_activite (id, code, libelle, est_projet) VALUES ('{Id("catP")}', 'CP{_sfx}', 'Projet', true), ('{Id("catH")}', 'CH{_sfx}', 'Hors projet', false);

            """;
        const string aFaire = "(SELECT s.id FROM planif.statut_workflow s JOIN planif.workflow w ON w.id = s.workflow_id WHERE w.code = 'WF_TACHE' AND s.est_initial)";
        const string termine = "(SELECT s.id FROM planif.statut_workflow s JOIN planif.workflow w ON w.id = s.workflow_id WHERE w.code = 'WF_TACHE' AND s.code = 'TERMINEE')";
        (string Cle, string Wbs, string Resp, string Statut, decimal? Reste, string? Debut, string? Fin)[] taches =
        [
            ("T1", "1.1", "a1", aFaire, 36, "2095-03-07", "2095-03-18"),
            ("T2", "1.2", "a1", aFaire, 45, "2095-02-28", "2095-03-11"),
            ("T5", "1.3", "a1", aFaire, 50, "2095-05-01", "2095-05-10"),
            ("T3", "2.1", "a2", aFaire, 4, "2095-03-14", "2095-03-14"),
            ("T3b", "2.2", "a2", termine, 100, "2095-03-07", "2095-03-18"),
            ("T3c", "2.3", "a2", aFaire, 8, null, null),
            ("T4", "3.1", "a3", aFaire, 100, "2095-03-07", "2095-03-18"),
        ];
        sql += string.Concat(taches.Select(t =>
            $"INSERT INTO planif.tache (id, phase_id, projet_id, code_wbs, titre, ordre, statut_id, responsable_id, reste_a_faire_h, date_debut_prevue, date_fin_prevue) VALUES ('{Id(t.Cle)}', '{Id("Ph")}', '{Id("P")}', '{t.Wbs}', '{t.Cle}', 1, {t.Statut}, '{Id(t.Resp)}', {t.Reste}, {(t.Debut is null ? "NULL" : $"'{t.Debut}'")}, {(t.Fin is null ? "NULL" : $"'{t.Fin}'")});\n"));
        // Feuille (agent, lundi, statut) puis saisies (jour, heures, catégorie).
        (string Agent, string Lundi, string Statut, (string Jour, decimal H, string Cat)[] Saisies)[] feuilles =
        [
            ("a1", "2095-03-07", "VALIDEE", [("2095-03-07", 8, "catH"), ("2095-03-08", 6, "catP")]),
            ("a2", "2095-03-07", "SOUMISE", [("2095-03-08", 2, "catH")]),
            ("a2", "2095-03-14", "BROUILLON", [("2095-03-15", 10, "catH")]),
            ("a3", "2095-03-14", "VERROUILLEE", [("2095-03-14", 4, "catH")]),
            ("a3", "2095-03-07", "REJETEE", [("2095-03-08", 5, "catH")]),
        ];
        foreach (var f in feuilles)
        {
            var feuille = Guid.CreateVersion7();
            sql += $"INSERT INTO temps.feuille_temps (id, agent_id, semaine_debut, statut, motif_rejet) VALUES ('{feuille}', '{Id(f.Agent)}', '{f.Lundi}', '{f.Statut}', {(f.Statut == "REJETEE" ? "'Motif'" : "NULL")});\n";
            sql += string.Concat(f.Saisies.Select(s =>
                $"INSERT INTO temps.saisie_temps (feuille_id, agent_id, date_saisie, duree_h, categorie_id) VALUES ('{feuille}', '{Id(f.Agent)}', '{s.Jour}', {s.H}, '{Id(s.Cat)}');\n"));
        }

        await using var c = pg.Ouvrir();
        await c.OpenAsync();
        await new NpgsqlCommand(sql, c).ExecuteNonQueryAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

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

    private static async Task<List<LignePlanChargeDto>> LireAsync(HttpClient c, string niveau, string? requete = null)
    {
        var r = await c.GetAsync($"/api/temps/plan-de-charge?{Periode}&niveau={niveau}{requete}");
        r.StatusCode.Should().Be(HttpStatusCode.OK, await r.Content.ReadAsStringAsync());
        return (await r.Content.ReadFromJsonAsync<List<LignePlanChargeDto>>())!;
    }

    [Fact]
    public async Task Agents_capacite_charge_hors_projet_taux_et_statuts_chiffres()
    {
        await using var f = Fabrique();

        var lignes = (await LireAsync(Client(f, "chefS"), "agent")).ToDictionary(l => l.Id);

        lignes.Should().HaveCount(4, "a1, a2, a3 et le chef du service");
        // En jours-homme (heures / 8). a1 : 64 h = 8 j de capacité, 56 h = 7 j de projet, 1 j hors projet : 64 / 64 = 100 % = pas de surcharge (seuil strict).
        Verifier(lignes[Id("a1")], 8m, 7m, 1m, 100m, StatutDOccupation.Ok, 0);
        // a2 : 36 h = 4,5 j ; 4 h = 0,5 j ; 2 h = 0,25 j ; 6 / 36 = 16,67 % ; la tâche sans dates est signalée, la tâche terminée ignorée.
        Verifier(lignes[Id("a2")], 4.5m, 0.5m, 0.25m, 16.67m, StatutDOccupation.SousCharge, 1);
        // a3 : capacité par défaut 40 h, demi-journée : 68 h = 8,5 j ; 100 h = 12,5 j ; 4 h = 0,5 j ; 104 / 68 = 152,94 %.
        Verifier(lignes[Id("a3")], 8.5m, 12.5m, 0.5m, 152.94m, StatutDOccupation.Surcharge, 0);
        Verifier(lignes[Id("chefS")], 9m, 0m, 0m, 0m, StatutDOccupation.SousCharge, 0);
    }

    [Fact]
    public async Task Taux_du_service_de_la_division_et_de_la_direction_sont_ponderes_et_non_une_moyenne_de_taux()
    {
        await using var f = Fabrique();
        var dir = Client(f, "dir");

        // Service S1 : capacité 64 + 36 + 68 + 72 = 240 h = 30 j ; charge 56 + 4 + 100 = 160 h = 20 j ; hors projet 8 + 2 + 4 = 14 h = 1,75 j ;
        // taux (160 + 14) / 240 = 72,5 %. La moyenne des taux d'agents serait (100 + 16,67 + 152,94 + 0) / 4 = 67,40 %.
        var service = (await LireAsync(dir, "service")).Should().ContainSingle(l => l.Id == Id("S1")).Subject;
        Verifier(service, 30m, 20m, 1.75m, 72.5m, StatutDOccupation.Ok, 1);
        service.TauxPct.Should().NotBe(67.40m);

        // Division V1 = S1 + chef de division (72 h) : 312 h = 39 j ; 174 / 312 = 55,77 %.
        Verifier((await LireAsync(dir, "division")).Single(l => l.Id == Id("V1")), 39m, 20m, 1.75m, 55.77m, StatutDOccupation.Ok, 1);
        // Direction D1 = V1 + directeur (72 h) : 384 h = 48 j ; 174 / 384 = 45,31 % : sous le seuil de 50 %.
        Verifier((await LireAsync(dir, "direction")).Single(l => l.Id == Id("D1")), 48m, 20m, 1.75m, 45.31m, StatutDOccupation.SousCharge, 1);
        (await LireAsync(dir, "service", $"&entiteId={Id("V1")}")).Should().ContainSingle().Which.Id.Should().Be(Id("S1"));
    }

    [Fact]
    public async Task Perimetre_hierarchique_entite_hors_perimetre_404_et_agent_sans_entite_403()
    {
        await using var f = Fabrique();
        var chefS = Client(f, "chefS");

        (await LireAsync(chefS, "service")).Should().ContainSingle().Which.Id.Should().Be(Id("S1"));
        (await LireAsync(chefS, "division")).Should().BeEmpty("un chef de service ne voit ni sa division ni sa direction");
        (await LireAsync(chefS, "direction")).Should().BeEmpty();
        (await chefS.GetAsync($"/api/temps/plan-de-charge?{Periode}&niveau=agent&entiteId={Id("D1")}")).StatusCode.Should().Be(HttpStatusCode.NotFound);

        var dir2 = Client(f, "dir2");
        (await LireAsync(dir2, "direction")).Select(l => l.Id).Should().BeEquivalentTo([Id("D2")]);
        (await LireAsync(dir2, "agent")).Select(l => l.Id).Should().BeEquivalentTo([Id("dir2")], "aucun agent de la branche D1");
        (await dir2.GetAsync($"/api/temps/plan-de-charge?{Periode}&niveau=service&entiteId={Id("S1")}")).StatusCode.Should().Be(HttpStatusCode.NotFound);

        (await Client(f, "a1").GetAsync($"/api/temps/plan-de-charge?{Periode}")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Theory]
    [InlineData("debut=2095-03-18&fin=2095-03-07")]
    [InlineData("debut=2095-01-01&fin=2096-03-01")]
    [InlineData("niveau=agent")]
    public async Task Periode_invalide_donne_400(string requete)
    {
        await using var f = Fabrique();

        (await Client(f, "dir").GetAsync($"/api/temps/plan-de-charge?{requete}")).StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Seuils_d_occupation_presents_dans_les_parametres_apres_migration()
    {
        await using var c = pg.Ouvrir();
        await c.OpenAsync();
        var valeurs = new List<string>();
        await using var lecteur = await new NpgsqlCommand("SELECT cle || '=' || valeur FROM commun.parametre WHERE cle IN ('temps.seuil_sous_charge_pct', 'temps.seuil_surcharge_pct') ORDER BY cle", c).ExecuteReaderAsync();
        while (await lecteur.ReadAsync())
        {
            valeurs.Add(lecteur.GetString(0));
        }

        valeurs.Should().Equal("temps.seuil_sous_charge_pct=50", "temps.seuil_surcharge_pct=100");
    }

    private static void Verifier(LignePlanChargeDto l, decimal capacite, decimal charge, decimal horsProjet, decimal taux, StatutDOccupation statut, int sansDates) =>
        (l.CapaciteJ, l.ChargeProjetJ, l.HorsProjetJ, l.TauxPct, l.Statut, l.TachesSansDates).Should().Be((capacite, charge, horsProjet, (decimal?)taux, statut, sansDates));
}
