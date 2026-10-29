using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Gprojet.Backend.Common.Evenements;
using Gprojet.Backend.Contracts.Temps;
using Gprojet.Backend.Entities.Temps;
using Gprojet.Backend.Infrastructure.Authentification;
using Gprojet.Backend.Infrastructure.Jobs;
using Gprojet.Backend.Orchestration.Temps;
using Gprojet.Backend.Repositories;
using Gprojet.Backend.Repositories.Organisation;
using Gprojet.Backend.Repositories.Temps;
using Gprojet.Backend.Services.Temps;
using Gprojet.Backend.Services.Temps.Evenements;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Quartz;

namespace Gprojet.Backend.Tests.Integration;

/// <summary>
/// Prévu, consommé, reste à faire et alerte de charge (P7-T05, H-120) sur pg-test, 8 h par jour. D1 (dir) → S1 (chefS ; a1 chef du projet P) ;
/// D2 (dir2). P (D1, EN_COURS, début réel 5/10/2026) : phase Ph, T1 (80 h = 10 j), T2 (sans estimation), T3 (80 h). Heures de a1 sur P :
/// T1 = 40 h VALIDEE + 28 h VERROUILLEE = 68 h (8,5 j, 85 %) ; T3 = 40 h VALIDEE + 20 h VERROUILLEE = 60 h (7,5 j, 75 %) ; T2 = 10 h VALIDEE ;
/// 4 h VALIDEE sans tâche ; 16 h BROUILLON, 16 h SOUMISE et 16 h REJETEE sur T1 qui ne comptent pas. Phase : 138 h sur 160 h ; projet : 142 h.
/// Q (D2, EN_COURS, sans date) : une tâche de 10 h dont dir2 a validé 9 h.
/// </summary>
[Collection(PgTestGroupe.Nom)]
[Trait("Category", "Integration")]
public sealed class SyntheseTempsApiTests(PgTestFixture pg) : IAsyncLifetime
{
    private static readonly DateTimeOffset Maintenant = new(2026, 10, 20, 12, 0, 0, TimeSpan.Zero);
    private readonly string _sfx = Guid.NewGuid().ToString("N")[..8];
    private readonly Dictionary<string, Guid> _ids = [];

    private Guid Id(string cle) => _ids[cle];

    private string Mat(string agent) => agent + _sfx;

    private sealed class Capteur : IPublicateurEvenements
    {
        public List<AlerteChargeConsommee> Alertes { get; } = [];

        public Task PublierAsync(IEvenementDomaine evenement, CancellationToken ct = default)
        {
            if (evenement is AlerteChargeConsommee a)
            {
                Alertes.Add(a);
            }

            return Task.CompletedTask;
        }
    }

    public async Task InitializeAsync()
    {
        string[] cles = ["D1", "S1", "D2", "dir", "chefS", "a1", "dir2", "P", "Ph", "T1", "T2", "T3", "Q", "QPh", "QT", "cat", "type"];
        foreach (var k in cles)
        {
            _ids[k] = Guid.CreateVersion7();
        }

        string N(string k) => Id(k).ToString("N");
        var sql = $"""
            INSERT INTO org.entite_organisationnelle (id, code, libelle, niveau, chemin) VALUES ('{Id("D1")}', 'D1{_sfx}', 'D1', 'DIRECTION', '{N("D1")}');
            INSERT INTO org.entite_organisationnelle (id, code, libelle, niveau, parent_id, chemin) VALUES ('{Id("S1")}', 'S1{_sfx}', 'S1', 'SERVICE', '{Id("D1")}', '{N("D1")}.{N("S1")}');
            INSERT INTO org.entite_organisationnelle (id, code, libelle, niveau, chemin) VALUES ('{Id("D2")}', 'D2{_sfx}', 'D2', 'DIRECTION', '{N("D2")}');
            """;
        (string Agent, string Entite)[] agents = [("dir", "D1"), ("chefS", "S1"), ("a1", "S1"), ("dir2", "D2")];
        sql += string.Concat(agents.Select(a =>
            $"INSERT INTO org.agent (id, matricule, nom, prenom, email, entite_id, actif) VALUES ('{Id(a.Agent)}', '{Mat(a.Agent)}', 'Nom{a.Agent}', 'Prenom', '{a.Agent}{_sfx}@x.ma', '{Id(a.Entite)}', true);\n" +
            $"INSERT INTO org.rattachement (agent_id, entite_id, date_debut) VALUES ('{Id(a.Agent)}', '{Id(a.Entite)}', '2026-01-01');\n"));
        sql += $"""
            UPDATE org.entite_organisationnelle SET responsable_id = '{Id("dir")}' WHERE id = '{Id("D1")}';
            UPDATE org.entite_organisationnelle SET responsable_id = '{Id("chefS")}' WHERE id = '{Id("S1")}';
            UPDATE org.entite_organisationnelle SET responsable_id = '{Id("dir2")}' WHERE id = '{Id("D2")}';
            INSERT INTO projet.type_projet (id, code, libelle) VALUES ('{Id("type")}', 'ST{_sfx}', 'T');
            INSERT INTO temps.categorie_activite (id, code, libelle, est_projet) VALUES ('{Id("cat")}', 'SY{_sfx}', 'Cat', true);
            INSERT INTO projet.projet (id, code, intitule, type_projet_id, createur_id, entite_creatrice_id, chemin_entite, statut, chef_projet_id, date_debut_reelle)
              VALUES ('{Id("P")}', 'SP-{_sfx}', 'Projet P', '{Id("type")}', '{Id("dir")}', '{Id("D1")}', '{N("D1")}', 'EN_COURS', '{Id("a1")}', '2026-10-05');
            INSERT INTO projet.projet (id, code, intitule, type_projet_id, createur_id, entite_creatrice_id, chemin_entite, statut, chef_projet_id)
              VALUES ('{Id("Q")}', 'SQ-{_sfx}', 'Projet Q', '{Id("type")}', '{Id("dir2")}', '{Id("D2")}', '{N("D2")}', 'EN_COURS', '{Id("dir2")}');
            INSERT INTO planif.phase (id, projet_id, nom, ordre) VALUES ('{Id("Ph")}', '{Id("P")}', 'Phase P', 1), ('{Id("QPh")}', '{Id("Q")}', 'Phase Q', 1);
            """;
        const string statut = "(SELECT s.id FROM planif.statut_workflow s JOIN planif.workflow w ON w.id = s.workflow_id WHERE w.code = 'WF_TACHE' AND s.est_initial)";
        sql += $"""
            INSERT INTO planif.tache (id, phase_id, projet_id, code_wbs, titre, ordre, statut_id, charge_estimee_h, reste_a_faire_h) VALUES
              ('{Id("T1")}', '{Id("Ph")}', '{Id("P")}', '1.1', 'T1', 1, {statut}, 80, 40),
              ('{Id("T2")}', '{Id("Ph")}', '{Id("P")}', '1.2', 'T2', 2, {statut}, NULL, NULL),
              ('{Id("T3")}', '{Id("Ph")}', '{Id("P")}', '1.3', 'T3', 3, {statut}, 80, 56),
              ('{Id("QT")}', '{Id("QPh")}', '{Id("Q")}', '1.1', 'QT', 1, {statut}, 10, NULL);
            """;
        // Une feuille par ligne : semaine (lundi), statut, agent, projet, tâche, heures par jour à partir du lundi.
        (string Lundi, string Statut, string Agent, string Projet, string? Tache, decimal[] Heures)[] feuilles =
        [
            ("2026-08-03", "VALIDEE", "a1", "P", "T1", [8, 8, 8, 8, 8]),
            ("2026-08-10", "VERROUILLEE", "a1", "P", "T1", [8, 8, 8, 4]),
            ("2026-08-17", "VALIDEE", "a1", "P", "T3", [8, 8, 8, 8, 8]),
            ("2026-08-24", "VERROUILLEE", "a1", "P", "T3", [8, 8, 4]),
            ("2026-08-31", "VALIDEE", "a1", "P", "T2", [8, 2]),
            ("2026-09-07", "VALIDEE", "a1", "P", null, [4]),
            ("2026-09-14", "BROUILLON", "a1", "P", "T1", [8, 8]),
            ("2026-09-21", "SOUMISE", "a1", "P", "T1", [8, 8]),
            ("2026-09-28", "REJETEE", "a1", "P", "T1", [8, 8]),
            ("2026-08-03", "VALIDEE", "dir2", "Q", "QT", [8, 1]),
        ];
        foreach (var f in feuilles)
        {
            var feuille = Guid.CreateVersion7();
            var rejet = f.Statut == "REJETEE" ? "'Motif'" : "NULL";
            sql += $"INSERT INTO temps.feuille_temps (id, agent_id, semaine_debut, statut, motif_rejet) VALUES ('{feuille}', '{Id(f.Agent)}', '{f.Lundi}', '{f.Statut}', {rejet});\n";
            var lundi = DateOnly.ParseExact(f.Lundi, "yyyy-MM-dd", CultureInfo.InvariantCulture);
            for (var i = 0; i < f.Heures.Length; i++)
            {
                sql += $"INSERT INTO temps.saisie_temps (feuille_id, agent_id, date_saisie, duree_h, categorie_id, projet_id, tache_id) VALUES ('{feuille}', '{Id(f.Agent)}', '{lundi.AddDays(i):yyyy-MM-dd}', {f.Heures[i].ToString(CultureInfo.InvariantCulture)}, '{Id("cat")}', '{Id(f.Projet)}', {(f.Tache is null ? "NULL" : $"'{Id(f.Tache)}'")});\n";
            }
        }

        await Executer(sql);
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private async Task Executer(string sql)
    {
        await using var c = pg.Ouvrir();
        await c.OpenAsync();
        await new NpgsqlCommand(sql, c).ExecuteNonQueryAsync();
    }

    private async Task<long> CompterAsync(string sql)
    {
        await using var c = pg.Ouvrir();
        await c.OpenAsync();
        return (long)(await new NpgsqlCommand(sql, c).ExecuteScalarAsync())!;
    }

    private Task DefinirSeuilAsync(int seuil) =>
        Executer($"UPDATE commun.parametre SET valeur = '{seuil}' WHERE cle = 'alerte.seuil_charge_consommee_pct'");

    /// <summary>Une exécution du job (horloge simulée au 20/10/2026) ; renvoie les alertes des projets P et Q de ce test.</summary>
    private async Task<List<AlerteChargeConsommee>> AlerterAsync()
    {
        var capteur = new Capteur();
        await using var db = pg.Contexte();
        var charges = new ChargeTempsRepository(db);
        var orchestrateur = new AlertesChargeOrchestrator(charges, new SyntheseChargeService(charges, new CalendrierRepository(db)),
            new HorlogeFactice { Maintenant = Maintenant }, new UnitOfWork(db), capteur);
        await orchestrateur.AlerterAsync();
        return [.. capteur.Alertes.Where(a => a.ProjetId == Id("P") || a.ProjetId == Id("Q"))];
    }

    [Fact]
    public async Task Premiere_passe_alerte_la_tache_a_85_pour_cent_la_phase_et_le_projet_mais_pas_la_tache_a_75_pour_cent()
    {
        var alertes = await AlerterAsync();

        var deP = alertes.Where(a => a.ProjetId == Id("P")).ToList();
        deP.Should().HaveCount(3);
        var tache = deP.Single(a => a.TypeElement == TypeElementCharge.Tache);
        tache.ElementId.Should().Be(Id("T1"), "T3 est à 7,5 j sur 10 j = 75 % : pas d'alerte ; T2 n'a pas d'estimation");
        (tache.EstimeJ, tache.ConsommeJ, tache.PctConsomme, tache.SeuilPct).Should().Be((10m, 8.5m, 85m, 80m));
        var phase = deP.Single(a => a.TypeElement == TypeElementCharge.Phase);
        (phase.ElementId, phase.EstimeJ, phase.ConsommeJ, phase.PctConsomme).Should().Be((Id("Ph"), 20m, 17.25m, 86.25m));
        var projet = deP.Single(a => a.TypeElement == TypeElementCharge.Projet);
        (projet.ElementId, projet.EstimeJ, projet.ConsommeJ, projet.PctConsomme).Should().Be((Id("P"), 20m, 17.75m, 88.75m));
        deP.Should().OnlyContain(a => a.ChefProjetId == Id("a1") && a.ResponsableEntiteId == Id("dir"));
    }

    [Fact]
    public async Task Le_chef_d_une_autre_direction_ne_recoit_pas_les_alertes_de_P_et_n_est_alerte_que_pour_Q()
    {
        var alertes = await AlerterAsync();

        alertes.Where(a => a.ProjetId == Id("P")).Should().OnlyContain(a => a.ChefProjetId != Id("dir2") && a.ResponsableEntiteId != Id("dir2"));
        var deQ = alertes.Where(a => a.ProjetId == Id("Q")).ToList();
        deQ.Should().HaveCount(3, "9 h sur 10 h = 90 % : tâche, phase et projet");
        deQ.Should().OnlyContain(a => a.ChefProjetId == Id("dir2") && a.ResponsableEntiteId == Id("dir2"));
    }

    [Fact]
    public async Task Second_passage_du_job_n_emet_aucune_seconde_alerte()
    {
        (await AlerterAsync()).Should().HaveCount(6);

        (await AlerterAsync()).Should().BeEmpty();
        (await AlerterAsync()).Should().BeEmpty();
    }

    [Fact]
    public async Task Sous_le_seuil_la_trace_disparait_et_un_nouveau_franchissement_realerte()
    {
        try
        {
            (await AlerterAsync()).Where(a => a.ProjetId == Id("P")).Should().HaveCount(3);

            await DefinirSeuilAsync(95);
            (await AlerterAsync()).Where(a => a.ProjetId == Id("P")).Should().BeEmpty("85 %, 86,25 % et 88,75 % sont sous 95 %");
            (await CompterAsync($"SELECT count(*) FROM temps.alerte_charge WHERE projet_id = '{Id("P")}' AND NOT est_supprime")).Should().Be(0);

            await DefinirSeuilAsync(80);
            (await AlerterAsync()).Where(a => a.ProjetId == Id("P")).Should().HaveCount(3, "nouveau franchissement");
        }
        finally
        {
            await DefinirSeuilAsync(80);
        }
    }

    [Fact]
    public async Task Le_seuil_est_lu_dans_le_parametre_existant_et_85_pour_cent_ne_declenche_pas_a_90()
    {
        try
        {
            await DefinirSeuilAsync(90);

            (await AlerterAsync()).Where(a => a.ProjetId == Id("P")).Should().BeEmpty();
        }
        finally
        {
            await DefinirSeuilAsync(80);
        }
    }

    [Fact]
    public async Task Synthese_sans_les_feuilles_brouillon_soumise_rejetee_et_reprevision_selon_la_formule()
    {
        await using var db = pg.Contexte();
        var charges = new ChargeTempsRepository(db);
        var service = new SyntheseChargeService(charges, new CalendrierRepository(db));

        var s = (await service.CalculerAsync(Id("P"), new DateOnly(2026, 10, 20)))!;

        s.Projet.ConsommeJ.Should().Be(17.75m, "142 h validées ou verrouillées, 48 h de brouillon / soumise / rejetée exclues");
        s.Projet.ResteJ.Should().Be(12m, "T1 40 h + T3 56 h = 96 h");
        // Début réel lundi 5/10 ; mardi 20/10 : 11 jours ouvrés écoulés. Estimé 20 j, reste 12 j => réalisé 8 j.
        // 12 * 11 / 8 = 16,5 => 17 jours ouvrés restants, à compter du 20/10 inclus : au plus tôt le mercredi 11/11/2026
        // (20-23/10 = 4, 26-30/10 = 9, 2-6/11 = 14, 9-11/11 = 17) ; un jour férié enregistré dans la base ne peut que le repousser.
        s.FinReprevue.Should().NotBeNull();
        s.FinReprevue!.Value.Should().BeOnOrAfter(new DateOnly(2026, 11, 11)).And.BeOnOrBefore(new DateOnly(2026, 11, 25));
        s.FinReprevue.Value.DayOfWeek.Should().NotBe(DayOfWeek.Saturday).And.NotBe(DayOfWeek.Sunday);

        var q = (await service.CalculerAsync(Id("Q"), new DateOnly(2026, 10, 20)))!;
        q.FinReprevue.Should().BeNull("aucune date de début : pas de vélocité, pas d'exception");
        (await service.CalculerAsync(Guid.NewGuid(), new DateOnly(2026, 10, 20))).Should().BeNull();
    }

    private WebApplicationFactory<Program> Fabrique(bool jobs) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
        {
            b.UseEnvironment("Development");
            b.UseSetting("ConnectionStrings:Gp", pg.Chaine);
            b.UseSetting(JobsServiceCollectionExtensions.CleActif, jobs ? "true" : "false");
        });

    private static HttpClient Client(WebApplicationFactory<Program> f, string matricule)
    {
        var c = f.CreateClient();
        c.DefaultRequestHeaders.Add(DevAuthHandler.EnTete, matricule);
        return c;
    }

    [Fact]
    public async Task Endpoint_synthese_chiffres_par_projet_phase_et_tache_et_404_hors_perimetre()
    {
        using var f = Fabrique(jobs: false);
        var url = $"/api/projets/{Id("P")}/temps/synthese";

        // P appartient à D1 : le chef du service S1, en dessous, ne le voit pas (affectation en cascade non faite).
        (await Client(f, Mat("chefS")).GetAsync(url)).StatusCode.Should().Be(HttpStatusCode.NotFound);

        var dto = (await Client(f, Mat("dir")).GetFromJsonAsync<SyntheseTempsDto>(url))!;
        dto.SeuilPct.Should().Be(80m);
        (dto.Projet.EstimeJ, dto.Projet.ConsommeJ, dto.Projet.ResteJ, dto.Projet.EcartJ, dto.Projet.PctConsomme, dto.Projet.EnAlerte)
            .Should().Be((20m, 17.75m, 12m, -2.25m, (decimal?)88.75m, true));
        dto.Phases.Should().ContainSingle().Which.Should().Match<LigneSyntheseDto>(p => p.Id == Id("Ph") && p.ConsommeJ == 17.25m && p.PctConsomme == 86.25m && p.EnAlerte);
        dto.Taches.Select(t => t.Id).Should().Equal(Id("T1"), Id("T2"), Id("T3"));
        (dto.Taches[0].EstimeJ, dto.Taches[0].ConsommeJ, dto.Taches[0].ResteJ, dto.Taches[0].EcartJ, dto.Taches[0].PctConsomme, dto.Taches[0].EnAlerte)
            .Should().Be((10m, 8.5m, 5m, -1.5m, (decimal?)85m, true));
        (dto.Taches[1].EstimeJ, dto.Taches[1].ConsommeJ, dto.Taches[1].PctConsomme, dto.Taches[1].EnAlerte).Should().Be((0m, 1.25m, (decimal?)null, false));
        (dto.Taches[2].EstimeJ, dto.Taches[2].ConsommeJ, dto.Taches[2].ResteJ, dto.Taches[2].PctConsomme, dto.Taches[2].EnAlerte)
            .Should().Be((10m, 7.5m, 7m, (decimal?)75m, false));
        dto.FinReprevue.Should().NotBeNull("début réel dans le passé, avancement réalisé de 8 j-h");

        var horsPerimetre = await Client(f, Mat("dir2")).GetAsync(url);
        horsPerimetre.StatusCode.Should().Be(HttpStatusCode.NotFound);
        var inconnu = await Client(f, Mat("dir2")).GetAsync($"/api/projets/{Guid.NewGuid()}/temps/synthese");
        inconnu.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await horsPerimetre.Content.ReadAsStringAsync()).Should().Contain("Projet introuvable.");
    }

    [Fact]
    public async Task Quartz_enregistre_le_job_de_charge_et_son_declencheur_quotidien_a_7h30_Casablanca()
    {
        using var f = Fabrique(jobs: true);
        var planificateur = await f.Services.GetRequiredService<ISchedulerFactory>().GetScheduler();

        ITrigger? declencheur = null;
        for (var i = 0; i < 50 && declencheur is null; i++)
        {
            declencheur = await planificateur.GetTrigger(new TriggerKey("alerte-charge-consommee-quotidien", "gprojet"));
            if (declencheur is null)
            {
                await Task.Delay(100);
            }
        }

        var cron = declencheur.Should().BeAssignableTo<ICronTrigger>().Subject;
        cron.CronExpressionString.Should().Be("0 30 7 * * ?");
        cron.TimeZone.Id.Should().Be("Africa/Casablanca");
        cron.JobKey.Should().Be(new JobKey("alerte-charge-consommee", "gprojet"));
        (await planificateur.GetJobDetail(cron.JobKey)).Should().NotBeNull();
    }
}
