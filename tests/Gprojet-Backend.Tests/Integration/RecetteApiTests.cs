using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Gprojet.Backend.Contracts.Qualite;
using Gprojet.Backend.Infrastructure.Authentification;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Npgsql;

namespace Gprojet.Backend.Tests.Integration;

/// <summary>
/// Cahier de recette sur pg-test (P15-T02) : génération depuis les critères d'acceptation (idempotente), campagne, exécution, anomalie de recette
/// (ticket ANOMALIE_RECETTE lié à l'exigence), couverture exacte, règles de statut, périmètre et droits.
/// </summary>
[Collection(PgTestGroupe.Nom)]
[Trait("Category", "Integration")]
public sealed class RecetteApiTests(PgTestFixture pg)
{
    private sealed record Monde(string Sfx, Guid Projet, Guid Tache, Guid TacheAutre, Guid Exg1, Guid Exg2, Guid Exg3);

    private async Task<T?> Scalaire<T>(string sql)
    {
        await using var c = pg.Ouvrir();
        await c.OpenAsync();
        var v = await new NpgsqlCommand(sql, c).ExecuteScalarAsync();
        return v is null or DBNull ? default : (T)v;
    }

    private async Task<Monde> SemerAsync()
    {
        var s = Guid.NewGuid().ToString("N")[..8];
        Guid N() => Guid.CreateVersion7();
        var (d1, d2, dir, hors, obs, type, projet, autre) = (N(), N(), N(), N(), N(), N(), N(), N());
        var (phase, tache, phaseB, tacheB, x1, x2, x3, x4, us) = (N(), N(), N(), N(), N(), N(), N(), N(), N());
        const string StatutTache = "(SELECT s.id FROM planif.statut_workflow s JOIN planif.workflow w ON w.id = s.workflow_id WHERE w.type_element = 'TACHE' AND s.est_initial LIMIT 1)";
        string Exigence(Guid id, int numero, string statut, string titre) =>
            $"INSERT INTO exigences.exigence (id, projet_id, numero, type_exigence, titre, statut) VALUES ('{id}', '{projet}', {numero}, 'FONCTIONNELLE', '{titre}', '{statut}');\n";
        var sql = $"""
            INSERT INTO org.entite_organisationnelle (id, code, libelle, niveau, chemin) VALUES ('{d1}', 'C1{s}', 'D1', 'DIRECTION', '{d1:N}');
            INSERT INTO org.entite_organisationnelle (id, code, libelle, niveau, chemin) VALUES ('{d2}', 'C2{s}', 'D2', 'DIRECTION', '{d2:N}');
            INSERT INTO org.agent (id, matricule, nom, prenom, email, entite_id) VALUES
              ('{dir}', 'dir{s}', 'Dir', 'P', 'dir{s}@x.ma', '{d1}'),
              ('{hors}', 'hors{s}', 'Hors', 'P', 'hors{s}@x.ma', '{d2}'),
              ('{obs}', 'obs{s}', 'Obs', 'P', 'obs{s}@x.ma', '{d1}');
            UPDATE org.entite_organisationnelle SET responsable_id = '{dir}' WHERE id = '{d1}';
            UPDATE org.entite_organisationnelle SET responsable_id = '{hors}' WHERE id = '{d2}';
            INSERT INTO projet.type_projet (id, code, libelle) VALUES ('{type}', 'T{s}', 'T');
            INSERT INTO projet.projet (id, code, intitule, type_projet_id, createur_id, entite_creatrice_id, chemin_entite)
              VALUES ('{projet}', 'PR-{s}', 'Projet recette', '{type}', '{dir}', '{d1}', '{d1:N}'),
                     ('{autre}', 'PA-{s}', 'Autre projet', '{type}', '{dir}', '{d1}', '{d1:N}');
            INSERT INTO projet.membre_projet (projet_id, agent_id, role_projet) VALUES ('{projet}', '{obs}', 'OBSERVATEUR');
            INSERT INTO planif.phase (id, projet_id, nom, ordre) VALUES ('{phase}', '{projet}', 'Phase', 1), ('{phaseB}', '{autre}', 'Phase', 1);
            INSERT INTO planif.tache (id, phase_id, projet_id, code_wbs, titre, ordre, statut_id)
              VALUES ('{tache}', '{phase}', '{projet}', '1', 'Tâche', 1, {StatutTache}), ('{tacheB}', '{phaseB}', '{autre}', '1', 'Tâche', 1, {StatutTache});
            """;
        sql += Exigence(x1, 1, "VALIDEE", "Exigence un") + Exigence(x2, 2, "VALIDEE", "Exigence deux") + Exigence(x3, 3, "BROUILLON", "Exigence trois")
            + Exigence(x4, 4, "REJETEE", "Exigence rejetee");
        sql += $"""
            INSERT INTO exigences.user_story (id, projet_id, numero, exigence_id, en_tant_que, je_veux) VALUES ('{us}', '{projet}', 1, '{x1}', 'usager', 'déposer un dossier');
            INSERT INTO exigences.critere_acceptation (user_story_id, ordre, etant_donne, quand, alors) VALUES
              ('{us}', 1, 'un usager connecté', 'il dépose un dossier complet', 'le dossier est enregistré'),
              ('{us}', 2, 'un usager connecté', E'il dépose un dossier incomplet\nil valide', 'un message d''erreur s''affiche');
            """;
        await using var c = pg.Ouvrir();
        await c.OpenAsync();
        await new NpgsqlCommand(sql, c).ExecuteNonQueryAsync();
        return new Monde(s, projet, tache, tacheB, x1, x2, x3);
    }

    private WebApplicationFactory<Program> Fabrique() => new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
    {
        b.UseEnvironment("Development");
        b.UseSetting("ConnectionStrings:Gp", pg.Chaine);
    });

    private static HttpClient Client(WebApplicationFactory<Program> f, string matricule)
    {
        var c = f.CreateClient();
        c.DefaultRequestHeaders.Add(DevAuthHandler.EnTete, matricule);
        return c;
    }

    private static string Url(Guid projet, string suite) => $"/api/projets/{projet}/recette/{suite}";

    private static async Task<T> Lire<T>(HttpResponseMessage r, HttpStatusCode attendu = HttpStatusCode.OK)
    {
        r.StatusCode.Should().Be(attendu, await r.Content.ReadAsStringAsync());
        return (await r.Content.ReadFromJsonAsync<T>())!;
    }

    [Fact]
    public async Task Echec_cree_une_anomalie_de_recette_liee_et_la_couverture_est_exacte()
    {
        var m = await SemerAsync();
        await using var f = Fabrique();
        var chef = Client(f, "dir" + m.Sfx);

        var plan = await Lire<PlanTestDto>(await chef.PostAsJsonAsync(Url(m.Projet, "plans"), new SaisiePlanTestDto("Recette V1", null, "1.0")), HttpStatusCode.Created);
        plan.Code.Should().Be("PT-001");

        // Génération depuis les 2 critères d'acceptation, puis idempotence.
        (await Lire<GenerationCahierDto>(await chef.PostAsync(Url(m.Projet, $"plans/{plan.Id}/generer"), null))).Should().Be(new GenerationCahierDto(2, 0));
        (await Lire<GenerationCahierDto>(await chef.PostAsync(Url(m.Projet, $"plans/{plan.Id}/generer"), null))).Should().Be(new GenerationCahierDto(0, 2));
        var cas = await Lire<List<CasTestDto>>(await chef.GetAsync(Url(m.Projet, $"plans/{plan.Id}/cas")));
        cas.Select(c => c.Code).Should().Equal("CT-001", "CT-002");
        cas.Should().OnlyContain(c => c.ExigenceId == m.Exg1 && c.CritereAcceptationId != null);
        cas[1].Etapes.Should().Contain("\n");

        // Couverture avant exécution : 3 exigences retenues (la rejetée est exclue), 1 couverte.
        var avant = await Lire<CouvertureExigencesDto>(await chef.GetAsync(Url(m.Projet, "couverture")));
        (avant.Total, avant.Couvertes, avant.Passees, avant.EnEchec, avant.Pourcentage).Should().Be((3, 1, 0, 0, 33.3m));
        avant.Lignes.Select(l => l.Statut).Should().Equal(StatutDeCouvertureTest.NonExecutee, StatutDeCouvertureTest.NonCouverte, StatutDeCouvertureTest.NonCouverte);

        // Cas manuel pour EXG-002, exigence d'un autre projet refusée.
        var manuel = await Lire<CasTestDto>(await chef.PostAsJsonAsync(Url(m.Projet, $"plans/{plan.Id}/cas"), new SaisieCasTestDto("Consulter un dossier", Etapes: "ouvrir\nlire", ExigenceId: m.Exg2)), HttpStatusCode.Created);
        manuel.Code.Should().Be("CT-003");
        (await chef.PostAsJsonAsync(Url(m.Projet, $"plans/{plan.Id}/cas"), new SaisieCasTestDto("X", ExigenceId: Guid.NewGuid()))).StatusCode.Should().Be(HttpStatusCode.BadRequest);

        // Une campagne exige un plan non archivé ; validation du plan puis campagne.
        (await chef.PutAsJsonAsync(Url(m.Projet, $"plans/{plan.Id}/statut"), new ChangerStatutPlanTestDto(StatutDePlanTest.Valide))).StatusCode.Should().Be(HttpStatusCode.OK);
        var campagne = await Lire<CampagneTestDto>(await chef.PostAsJsonAsync(Url(m.Projet, "campagnes"), new SaisieCampagneTestDto(plan.Id, "Recette VABF", "1.0.0")), HttpStatusCode.Created);
        campagne.Code.Should().Be("CAM-001");
        campagne.Statut.Should().Be(StatutDeCampagne.Planifiee);
        var detail = await Lire<DetailCampagneTestDto>(await chef.GetAsync(Url(m.Projet, $"campagnes/{campagne.Id}")));
        detail.Executions.Should().HaveCount(3).And.OnlyContain(e => e.Statut == StatutDExecutionTest.NonExecute);
        var exec = detail.Executions.ToDictionary(e => e.CasTestId);

        string Exe(Guid casId) => Url(m.Projet, $"campagnes/{campagne.Id}/executions/{exec[casId].Id}");
        (await Lire<ExecutionTestDto>(await chef.PutAsJsonAsync(Exe(cas[0].Id), new ExecuterTestDto(StatutDExecutionTest.Passe)))).Statut.Should().Be(StatutDExecutionTest.Passe);
        // Étape en échec hors du cas : 400 ; échec valide ensuite.
        (await chef.PutAsJsonAsync(Exe(cas[1].Id), new ExecuterTestDto(StatutDExecutionTest.Echec, "boom", EtapeEnEchec: 9))).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var echec = await Lire<ExecutionTestDto>(await chef.PutAsJsonAsync(Exe(cas[1].Id), new ExecuterTestDto(StatutDExecutionTest.Echec, "message absent", EtapeEnEchec: 2)));
        echec.EtapeEnEchec.Should().Be(2);
        (await Lire<ExecutionTestDto>(await chef.PutAsJsonAsync(Exe(manuel.Id), new ExecuterTestDto(StatutDExecutionTest.Passe)))).Statut.Should().Be(StatutDExecutionTest.Passe);
        (await chef.PutAsJsonAsync(Exe(cas[0].Id), new ExecuterTestDto(StatutDExecutionTest.Passe))).StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await Lire<DetailCampagneTestDto>(await chef.GetAsync(Url(m.Projet, $"campagnes/{campagne.Id}")))).Campagne.Statut.Should().Be(StatutDeCampagne.EnCours);

        // Anomalie : refusée sur un passage réussi, tâche d'un autre projet introuvable, puis créée depuis l'échec.
        (await chef.PostAsJsonAsync(Exe(cas[0].Id) + "/anomalie", new CreerAnomalieDto(m.Tache))).StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await chef.PostAsJsonAsync(Exe(cas[1].Id) + "/anomalie", new CreerAnomalieDto(m.TacheAutre))).StatusCode.Should().Be(HttpStatusCode.NotFound);
        var anomalie = await Lire<AnomalieRecetteDto>(await chef.PostAsJsonAsync(Exe(cas[1].Id) + "/anomalie", new CreerAnomalieDto(m.Tache)), HttpStatusCode.Created);
        anomalie.Execution.TicketId.Should().Be(anomalie.TicketId);
        anomalie.NumeroTicket.Should().StartWith($"PR-{m.Sfx}-T");
        (await Scalaire<string>($"SELECT t.code FROM planif.ticket k JOIN planif.type_ticket t ON t.id = k.type_ticket_id WHERE k.id = '{anomalie.TicketId}'")).Should().Be("ANOMALIE_RECETTE");
        (await Scalaire<Guid>($"SELECT ticket_id FROM qualite.execution_test WHERE id = '{echec.Id}'")).Should().Be(anomalie.TicketId);
        (await Scalaire<Guid>($"SELECT exigence_id FROM exigences.lien_tracabilite WHERE ticket_id = '{anomalie.TicketId}' AND NOT est_supprime")).Should().Be(m.Exg1);
        (await Scalaire<string>($"SELECT etapes_reproduction FROM planif.ticket WHERE id = '{anomalie.TicketId}'")).Should().Contain("\n");
        (await chef.PostAsJsonAsync(Exe(cas[1].Id) + "/anomalie", new CreerAnomalieDto(m.Tache))).StatusCode.Should().Be(HttpStatusCode.Conflict);

        // Couverture exacte après exécution : EXG-001 en échec (un cas passé, un en échec), EXG-002 passée, EXG-003 non couverte.
        var apres = await Lire<CouvertureExigencesDto>(await chef.GetAsync(Url(m.Projet, "couverture")));
        (apres.Total, apres.Couvertes, apres.Passees, apres.EnEchec, apres.Pourcentage).Should().Be((3, 2, 1, 1, 66.7m));
        apres.Lignes.Select(l => (l.Code, l.NombreCas, l.Statut)).Should().Equal(
            ("EXG-001", 2, StatutDeCouvertureTest.EnEchec), ("EXG-002", 1, StatutDeCouvertureTest.Passee), ("EXG-003", 0, StatutDeCouvertureTest.NonCouverte));

        // Re-test : le nouveau passage réussi remplace le dernier résultat (EXG-001 devient passée).
        var retest = await Lire<ExecutionTestDto>(await chef.PostAsync(Exe(cas[1].Id) + "/retest", null));
        (await chef.PostAsync(Exe(cas[1].Id) + "/retest", null)).StatusCode.Should().Be(HttpStatusCode.Conflict);
        await Lire<ExecutionTestDto>(await chef.PutAsJsonAsync(Url(m.Projet, $"campagnes/{campagne.Id}/executions/{retest.Id}"), new ExecuterTestDto(StatutDExecutionTest.Passe)));
        var final = await Lire<CouvertureExigencesDto>(await chef.GetAsync(Url(m.Projet, "couverture")));
        (final.Passees, final.EnEchec).Should().Be((2, 0));

        // Campagne terminée : plus d'exécution.
        (await chef.PostAsync(Url(m.Projet, $"campagnes/{campagne.Id}/terminer"), null)).StatusCode.Should().Be(HttpStatusCode.OK);
        (await chef.PostAsync(Exe(cas[0].Id) + "/retest", null)).StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Droits_perimetre_et_statuts()
    {
        var m = await SemerAsync();
        await using var f = Fabrique();
        var chef = Client(f, "dir" + m.Sfx);
        var plan = await Lire<PlanTestDto>(await chef.PostAsJsonAsync(Url(m.Projet, "plans"), new SaisiePlanTestDto("Plan")), HttpStatusCode.Created);

        // Plan sans cas : ni validation ni campagne (409).
        (await chef.PutAsJsonAsync(Url(m.Projet, $"plans/{plan.Id}/statut"), new ChangerStatutPlanTestDto(StatutDePlanTest.Valide))).StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await chef.PostAsJsonAsync(Url(m.Projet, "campagnes"), new SaisieCampagneTestDto(plan.Id, "C", "1"))).StatusCode.Should().Be(HttpStatusCode.Conflict);
        // Un cas automatisé exige son nom (422/400 de validation).
        (await chef.PostAsJsonAsync(Url(m.Projet, $"plans/{plan.Id}/cas"), new SaisieCasTestDto("Auto", TypeCas: TypeDeCasTest.Automatise))).StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var observateur = Client(f, "obs" + m.Sfx);
        (await observateur.GetAsync(Url(m.Projet, "plans"))).StatusCode.Should().Be(HttpStatusCode.OK);
        (await observateur.PostAsJsonAsync(Url(m.Projet, "plans"), new SaisiePlanTestDto("Interdit"))).StatusCode.Should().Be(HttpStatusCode.Forbidden);

        var etranger = Client(f, "hors" + m.Sfx);
        (await etranger.GetAsync(Url(m.Projet, "plans"))).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await etranger.GetAsync(Url(m.Projet, "couverture"))).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await etranger.PostAsJsonAsync(Url(m.Projet, "plans"), new SaisiePlanTestDto("Fuite"))).StatusCode.Should().Be(HttpStatusCode.NotFound);

        // Plan archivé : lecture seule.
        (await chef.PutAsJsonAsync(Url(m.Projet, $"plans/{plan.Id}/statut"), new ChangerStatutPlanTestDto(StatutDePlanTest.Archive))).StatusCode.Should().Be(HttpStatusCode.OK);
        (await chef.PutAsJsonAsync(Url(m.Projet, $"plans/{plan.Id}"), new SaisiePlanTestDto("Modif"))).StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await chef.PostAsJsonAsync(Url(m.Projet, $"plans/{plan.Id}/generer"), new object())).StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    private const string RapportExemple = """
        <?xml version="1.0" encoding="UTF-8"?>
        <testsuites>
          <testsuite name="Suite" tests="4">
            <testcase classname="App.Tests.Login" name="ok" time="0.250"/>
            <testcase classname="App.Tests.Login" name="ko" time="1.5"><failure message="attendu 1, obtenu 2">trace</failure></testcase>
            <testcase classname="App.Tests.Login" name="ignore"><skipped/></testcase>
            <testcase classname="App.Tests.Inconnu" name="x" time="0.1"/>
          </testsuite>
        </testsuites>
        """;

    [Fact]
    public async Task Import_junit_cree_les_executions_automatiques_avec_les_bons_statuts()
    {
        var m = await SemerAsync();
        await using var f = Fabrique();
        var chef = Client(f, "dir" + m.Sfx);
        var plan = await Lire<PlanTestDto>(await chef.PostAsJsonAsync(Url(m.Projet, "plans"), new SaisiePlanTestDto("Auto")), HttpStatusCode.Created);
        async Task<CasTestDto> Auto(string nom) => await Lire<CasTestDto>(await chef.PostAsJsonAsync(Url(m.Projet, $"plans/{plan.Id}/cas"),
            new SaisieCasTestDto(nom, TypeCas: TypeDeCasTest.Automatise, NomAutomatise: $"App.Tests.Login.{nom}")), HttpStatusCode.Created);
        var (ok, ko, ignore, absent) = (await Auto("ok"), await Auto("ko"), await Auto("ignore"), await Auto("absent"));
        (await chef.PutAsJsonAsync(Url(m.Projet, $"plans/{plan.Id}/statut"), new ChangerStatutPlanTestDto(StatutDePlanTest.Valide))).StatusCode.Should().Be(HttpStatusCode.OK);
        var campagne = await Lire<CampagneTestDto>(await chef.PostAsJsonAsync(Url(m.Projet, "campagnes"), new SaisieCampagneTestDto(plan.Id, "Pipeline", "1.0.0")), HttpStatusCode.Created);
        var import = Url(m.Projet, $"campagnes/{campagne.Id}/import-junit");

        (await chef.PostAsJsonAsync(import, new ImporterRapportJunitDto("pas du xml"))).StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var resultat = await Lire<ResultatImportJunitDto>(await chef.PostAsJsonAsync(import, new ImporterRapportJunitDto(RapportExemple, "4242")));
        resultat.Importes.Should().Be(3);
        resultat.NonRapproches.Should().Equal("App.Tests.Inconnu.x");

        var detail = await Lire<DetailCampagneTestDto>(await chef.GetAsync(Url(m.Projet, $"campagnes/{campagne.Id}")));
        detail.Campagne.Statut.Should().Be(StatutDeCampagne.EnCours);
        detail.Executions.Should().HaveCount(4);
        var parCas = detail.Executions.ToDictionary(e => e.CasTestId);
        (parCas[ok.Id].Statut, parCas[ok.Id].DureeMs).Should().Be((StatutDExecutionTest.Passe, 250));
        (parCas[ko.Id].Statut, parCas[ko.Id].Commentaire).Should().Be((StatutDExecutionTest.Echec, "attendu 1, obtenu 2"));
        parCas[ignore.Id].Statut.Should().Be(StatutDExecutionTest.NonApplicable);
        parCas[absent.Id].Statut.Should().Be(StatutDExecutionTest.NonExecute);
        detail.Executions.Where(e => e.CasTestId != absent.Id).Should().OnlyContain(e => e.Source == SourceDExecutionTest.Automatique && e.ExecuteLe != null);
        (await Scalaire<long>($"SELECT count(*) FROM qualite.execution_test WHERE campagne_id = '{campagne.Id}' AND pipeline_id = '4242'")).Should().Be(3);

        // Second import : nouveaux passages (re-test) sans écraser l'historique.
        (await Lire<ResultatImportJunitDto>(await chef.PostAsJsonAsync(import, new ImporterRapportJunitDto(RapportExemple)))).Importes.Should().Be(3);
        (await Scalaire<long>($"SELECT count(*) FROM qualite.execution_test WHERE campagne_id = '{campagne.Id}'")).Should().Be(7);

        (await chef.PostAsync(Url(m.Projet, $"campagnes/{campagne.Id}/terminer"), null)).StatusCode.Should().Be(HttpStatusCode.OK);
        (await chef.PostAsJsonAsync(import, new ImporterRapportJunitDto(RapportExemple))).StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await Client(f, "obs" + m.Sfx).PostAsJsonAsync(import, new ImporterRapportJunitDto(RapportExemple))).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await Client(f, "hors" + m.Sfx).PostAsJsonAsync(import, new ImporterRapportJunitDto(RapportExemple))).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Qualite_code_sans_sonar_configure_renvoie_des_indicateurs_absents()
    {
        var m = await SemerAsync();
        await using var f = Fabrique();
        var r = await Lire<QualiteCodeDto>(await Client(f, "dir" + m.Sfx).GetAsync(Url(m.Projet, "qualite-code")));
        (r.Disponible, r.CleProjet, r.DetteMinutes, r.Couverture).Should().Be((false, $"PR-{m.Sfx}", null, null));
        (await Client(f, "hors" + m.Sfx).GetAsync(Url(m.Projet, "qualite-code"))).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Pv_liste_passes_echoues_reserves_et_la_validation_est_tracee_et_immuable()
    {
        var m = await SemerAsync();
        await using var f = Fabrique();
        var chef = Client(f, "dir" + m.Sfx);
        var plan = await Lire<PlanTestDto>(await chef.PostAsJsonAsync(Url(m.Projet, "plans"), new SaisiePlanTestDto("Recette")), HttpStatusCode.Created);
        await chef.PostAsync(Url(m.Projet, $"plans/{plan.Id}/generer"), null);
        await chef.PostAsJsonAsync(Url(m.Projet, $"plans/{plan.Id}/cas"), new SaisieCasTestDto("Cas non exécuté", ExigenceId: m.Exg2));
        var cas = await Lire<List<CasTestDto>>(await chef.GetAsync(Url(m.Projet, $"plans/{plan.Id}/cas")));
        await chef.PutAsJsonAsync(Url(m.Projet, $"plans/{plan.Id}/statut"), new ChangerStatutPlanTestDto(StatutDePlanTest.Valide));
        var campagne = await Lire<CampagneTestDto>(await chef.PostAsJsonAsync(Url(m.Projet, "campagnes"), new SaisieCampagneTestDto(plan.Id, "Recette VSR", "2.0.0", TypeDeCampagne.Vsr)), HttpStatusCode.Created);
        var detail = await Lire<DetailCampagneTestDto>(await chef.GetAsync(Url(m.Projet, $"campagnes/{campagne.Id}")));
        var exec = detail.Executions.ToDictionary(e => e.CasTestId);
        string Exe(Guid id) => Url(m.Projet, $"campagnes/{campagne.Id}/executions/{exec[id].Id}");
        await chef.PutAsJsonAsync(Exe(cas[0].Id), new ExecuterTestDto(StatutDExecutionTest.Passe));
        await chef.PutAsJsonAsync(Exe(cas[1].Id), new ExecuterTestDto(StatutDExecutionTest.Echec, "boom"));

        var pvUrl = Url(m.Projet, $"campagnes/{campagne.Id}/pv");
        var brouillon = await Lire<PvRecetteDto>(await chef.GetAsync(pvUrl));
        (brouillon.Type, brouillon.Statut, brouillon.CodeCampagne, brouillon.CodePlan, brouillon.Version).Should().Be((TypeDeCampagne.Vsr, StatutDePv.Brouillon, "CAM-001", "PT-001", "2.0.0"));
        brouillon.Passes.Select(l => l.Code).Should().Equal("CT-001");
        brouillon.Echoues.Select(l => (l.Code, l.Commentaire)).Should().Equal(("CT-002", "boom"));
        brouillon.NonExecutes.Select(l => l.Code).Should().Equal("CT-003");
        brouillon.Couverture.Total.Should().Be(3);

        // Validation : campagne non terminée, observateur et hors périmètre refusés.
        var valider = pvUrl + "/valider";
        (await chef.PostAsJsonAsync(valider, new ReservesPvDto(null))).StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await Lire<PvRecetteDto>(await chef.PutAsJsonAsync(pvUrl + "/reserves", new ReservesPvDto("  Lenteur à corriger  ")))).Reserves.Should().Be("Lenteur à corriger");
        await chef.PostAsync(Url(m.Projet, $"campagnes/{campagne.Id}/terminer"), null);
        (await Client(f, "obs" + m.Sfx).PostAsJsonAsync(valider, new ReservesPvDto(null))).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await Client(f, "hors" + m.Sfx).PostAsJsonAsync(valider, new ReservesPvDto(null))).StatusCode.Should().Be(HttpStatusCode.NotFound);

        var signe = await Lire<PvRecetteDto>(await chef.PostAsJsonAsync(valider, new ReservesPvDto("Validé avec réserve : lenteur")));
        (signe.Statut, signe.ValideParId is not null, signe.ValideLe is not null, signe.Reserves).Should().Be((StatutDePv.Valide, true, true, "Validé avec réserve : lenteur"));

        // Historique d'audit : statut, validateur, date et réserves tracés.
        foreach (var champ in new[] { "statut", "valide_par_id", "valide_le", "reserves" })
        {
            (await Scalaire<long>($"SELECT count(*) FROM commun.historique WHERE type_cible = 'campagne_test' AND cible_id = '{campagne.Id}' AND champ = '{champ}'")).Should().BeGreaterThan(0, champ);
        }
        (await Scalaire<string>($"SELECT nouvelle_valeur FROM commun.historique WHERE type_cible = 'campagne_test' AND cible_id = '{campagne.Id}' AND champ = 'statut' ORDER BY id DESC LIMIT 1")).Should().Be("VALIDEE");

        // PV signé immuable.
        (await chef.PostAsJsonAsync(valider, new ReservesPvDto(null))).StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await chef.PutAsJsonAsync(pvUrl + "/reserves", new ReservesPvDto("autre"))).StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await chef.PostAsync(Exe(cas[0].Id) + "/retest", null)).StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await Lire<PvRecetteDto>(await chef.GetAsync(pvUrl))).Reserves.Should().Be("Validé avec réserve : lenteur");
    }
}
