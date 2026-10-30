using System.Diagnostics;
using FluentAssertions;
using Gprojet.Backend.Common;
using Gprojet.Backend.Common.Reporting;
using Gprojet.Backend.Entities.Organisation;
using Gprojet.Backend.Entities.Planification;
using Gprojet.Backend.Entities.Projets;
using Gprojet.Backend.Repositories;
using Gprojet.Backend.Repositories.Organisation;
using Gprojet.Backend.Repositories.Reporting;
using Gprojet.Backend.Services.Reporting;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Gprojet.Backend.Tests.Integration;

/// <summary>
/// Requêtes de reporting (P8-T01) sur un jeu dédié de pg-test, à la date J = 15/06/2095 (horloge UTC). Organigramme isolé par suffixe :
/// <code>
/// D (dir) ─ V1 (chefV1) ─ S11 (chefS11 ; a1)        D2 (dir2) ─ V3 : autre direction, jamais visible
///         │             └ S12 (chefS12)
///         └ V2 (chefV2) ─ S21 (chefS21 ; a2)
/// projet entité statut          type prio     météo  fin prévue avanc. estimé conso reste  tâches en retard
/// P1     S11    EN_COURS        TA   HAUTE    ROUGE  J-10       40     60     50    30     1 (t1 ; t2 terminée)
/// P2     S12    EN_COURS        TB   NORMALE  ORANGE J+30       80     10     12    5      0 → dépassement (12 > 10)
/// P3     V1     BROUILLON       TA   BASSE    VERT   —          0      0      0     0      0
/// P4     S21    EN_COURS        TA   CRITIQUE ROUGE  J-3        20     16     4     16     0
/// P5     D      EN_AFFECTATION  TB   HAUTE    VERT   —          0      0      0     0      0 (en attente chez V1 depuis 6 j)
/// P6     D2     EN_COURS        TA   CRITIQUE ROUGE  J-30       0      100    10    100    1
/// P7     S12    CLOTURE         TB   NORMALE  VERT   J-50       100    0      0     0      0
/// </code>
/// Consommé : feuilles VALIDEE et VERROUILLEE seulement (8 h de brouillon sur P1 ignorées).
/// </summary>
[Collection(PgTestGroupe.Nom)]
[Trait("Category", "Integration")]
public sealed class ReportingRequetesTests(PgTestFixture pg) : IAsyncLifetime
{
    private static readonly DateOnly J = new(2095, 6, 15);
    private readonly string _sfx = Guid.NewGuid().ToString("N")[..8];
    private readonly Dictionary<string, Guid> _ids = [];

    private Guid Id(string cle) => _ids.TryGetValue(cle, out var id) ? id : _ids[cle] = Guid.CreateVersion7();

    private string Code(string cle) => $"{cle}-{_sfx}";

    private static string Jour(int decalage) => J.AddDays(decalage).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);

    private static string Instant(int decalage) => $"{Jour(decalage)} 10:00:00+00";

    public async Task InitializeAsync()
    {
        string N(string k) => Id(k).ToString("N");
        var entites = new (string Cle, string Niveau, string? Parent, string Chemin, string Chef)[]
        {
            ("D", "DIRECTION", null, N("D"), "dir"),
            ("V1", "DIVISION", "D", $"{N("D")}.{N("V1")}", "chefV1"),
            ("V2", "DIVISION", "D", $"{N("D")}.{N("V2")}", "chefV2"),
            ("S11", "SERVICE", "V1", $"{N("D")}.{N("V1")}.{N("S11")}", "chefS11"),
            ("S12", "SERVICE", "V1", $"{N("D")}.{N("V1")}.{N("S12")}", "chefS12"),
            ("S21", "SERVICE", "V2", $"{N("D")}.{N("V2")}.{N("S21")}", "chefS21"),
            ("D2", "DIRECTION", null, N("D2"), "dir2"),
            ("V3", "DIVISION", "D2", $"{N("D2")}.{N("V3")}", "chefV3"),
        };
        var chemin = entites.ToDictionary(e => e.Cle, e => e.Chemin);
        var sql = string.Concat(entites.Select(e =>
            $"INSERT INTO org.entite_organisationnelle (id, code, libelle, niveau, parent_id, chemin) VALUES ('{Id(e.Cle)}', '{Code(e.Cle)}', 'E {e.Cle}', '{e.Niveau}', {(e.Parent is null ? "NULL" : $"'{Id(e.Parent)}'")}, '{e.Chemin}');\n"));
        var rattachement = entites.ToDictionary(e => e.Chef, e => e.Cle);
        rattachement["a1"] = "S11";
        rattachement["a2"] = "S21";
        rattachement["a3"] = "V3";
        sql += string.Concat(rattachement.Select(a =>
            $"INSERT INTO org.agent (id, matricule, nom, prenom, email, entite_id) VALUES ('{Id(a.Key)}', '{Code(a.Key)}', 'Nom{a.Key}', 'P', '{a.Key}{_sfx}@x.ma', '{Id(a.Value)}');\n"));
        sql += string.Concat(entites.Select(e => $"UPDATE org.entite_organisationnelle SET responsable_id = '{Id(e.Chef)}' WHERE id = '{Id(e.Cle)}';\n"));
        sql += $"""
            INSERT INTO projet.type_projet (id, code, libelle) VALUES ('{Id("TA")}', 'TA{_sfx}', 'TA'), ('{Id("TB")}', 'TB{_sfx}', 'TB');
            INSERT INTO temps.categorie_activite (id, code, libelle, est_projet) VALUES ('{Id("cat")}', 'RC{_sfx}', 'Projet', true);

            """;

        (string Cle, string Entite, string Statut, string Type, string Prio, string Meteo, int? Fin, int Avancement)[] projets =
        [
            ("P1", "S11", "EN_COURS", "TA", "HAUTE", "ROUGE", -10, 40),
            ("P2", "S12", "EN_COURS", "TB", "NORMALE", "ORANGE", 30, 80),
            ("P3", "V1", "BROUILLON", "TA", "BASSE", "VERT", null, 0),
            ("P4", "S21", "EN_COURS", "TA", "CRITIQUE", "ROUGE", -3, 20),
            ("P5", "D", "EN_AFFECTATION", "TB", "HAUTE", "VERT", null, 0),
            ("P6", "D2", "EN_COURS", "TA", "CRITIQUE", "ROUGE", -30, 0),
            ("P7", "S12", "CLOTURE", "TB", "NORMALE", "VERT", -50, 100),
        ];
        sql += string.Concat(projets.Select(p =>
            $"INSERT INTO projet.projet (id, code, intitule, type_projet_id, createur_id, entite_creatrice_id, entite_porteuse_id, chemin_entite, statut, priorite, meteo, date_fin_prevue, avancement_pct) " +
            $"VALUES ('{Id(p.Cle)}', '{Code(p.Cle)}', 'Projet {p.Cle}', '{Id(p.Type)}', '{Id("dir")}', '{Id(p.Entite)}', '{Id(p.Entite)}', '{chemin[p.Entite]}', '{p.Statut}', '{p.Prio}', '{p.Meteo}', {(p.Fin is { } f ? $"'{Jour(f)}'" : "NULL")}, {p.Avancement});\n"));

        // Phases : Ph1, Ph4 et Ph6 en validation ; Ph2 en cours (sa demande en attente est périmée et ne compte pas).
        sql += string.Concat(new[] { ("Ph1", "P1", "EN_VALIDATION"), ("Ph2", "P2", "EN_COURS"), ("Ph4", "P4", "EN_VALIDATION"), ("Ph6", "P6", "EN_VALIDATION") }.Select(p =>
            $"INSERT INTO planif.phase (id, projet_id, nom, ordre, statut) VALUES ('{Id(p.Item1)}', '{Id(p.Item2)}', 'Phase {p.Item2}', 1, '{p.Item3}');\n"));

        static string Statut(string wf, string code) =>
            $"(SELECT s.id FROM planif.statut_workflow s JOIN planif.workflow w ON w.id = s.workflow_id WHERE w.code = '{wf}' AND s.code = '{code}')";
        (string Cle, string Phase, string Projet, string Statut, decimal Estime, decimal? Reste, int Avancement, int? Fin)[] taches =
        [
            ("t1", "Ph1", "P1", "A_FAIRE", 40, 30, 0, -5),
            ("t2", "Ph1", "P1", "TERMINEE", 20, null, 100, -20),
            ("t3", "Ph2", "P2", "A_FAIRE", 10, null, 50, 10),
            ("t4", "Ph4", "P4", "A_FAIRE", 16, 16, 0, null),
            ("t6", "Ph6", "P6", "A_FAIRE", 100, 100, 0, -1),
        ];
        sql += string.Concat(taches.Select(t =>
            $"INSERT INTO planif.tache (id, phase_id, projet_id, code_wbs, titre, ordre, statut_id, charge_estimee_h, reste_a_faire_h, avancement_pct, date_fin_prevue) " +
            $"VALUES ('{Id(t.Cle)}', '{Id(t.Phase)}', '{Id(t.Projet)}', '1.{t.Cle}', '{t.Cle}', 1, {Statut("WF_TACHE", t.Statut)}, {t.Estime}, {(t.Reste is { } r ? r.ToString(System.Globalization.CultureInfo.InvariantCulture) : "NULL")}, {t.Avancement}, {(t.Fin is { } f ? $"'{Jour(f)}'" : "NULL")});\n"));

        // Feuilles (agent, lundi, statut) puis saisies (projet, tâche, heures).
        var lundi = J.AddDays(-(((int)J.DayOfWeek + 6) % 7));
        (string Agent, int Semaine, string Statut, (string Projet, string Tache, decimal H)[] Saisies)[] feuilles =
        [
            ("a1", -1, "VALIDEE", [("P1", "t1", 20), ("P1", "t1", 20), ("P1", "t2", 10)]),
            ("a1", -2, "VERROUILLEE", [("P2", "t3", 12)]),
            ("a1", 0, "BROUILLON", [("P1", "t1", 8)]),
            ("a2", -1, "VALIDEE", [("P4", "t4", 4)]),
            ("a3", -1, "VALIDEE", [("P6", "t6", 10)]),
        ];
        foreach (var f in feuilles)
        {
            var feuille = Guid.CreateVersion7();
            var debut = lundi.AddDays(7 * f.Semaine);
            sql += $"INSERT INTO temps.feuille_temps (id, agent_id, semaine_debut, statut) VALUES ('{feuille}', '{Id(f.Agent)}', '{debut:yyyy-MM-dd}', '{f.Statut}');\n";
            sql += string.Concat(f.Saisies.Select((s, i) =>
                $"INSERT INTO temps.saisie_temps (feuille_id, agent_id, date_saisie, duree_h, categorie_id, projet_id, tache_id) VALUES ('{feuille}', '{Id(f.Agent)}', '{debut.AddDays(i):yyyy-MM-dd}', {s.H}, '{Id("cat")}', '{Id(s.Projet)}', '{Id(s.Tache)}');\n"));
        }

        // Affectations (projet, source, cible, niveau, statut, active, affectée à J+x, répondue à J+y).
        (string Projet, string Source, string Cible, string Niveau, string Statut, bool Active, int Le, int? Reponse)[] affectations =
        [
            ("P1", "D", "V1", "DIVISION", "ACCEPTEE", false, -40, -38),
            ("P1", "V1", "S11", "SERVICE", "ACCEPTEE", true, -37, -36),
            ("P3", "D", "V1", "DIVISION", "ANNULEE", false, -50, null),
            ("P4", "D", "V2", "DIVISION", "ACCEPTEE", true, -30, -25),
            ("P5", "D", "V2", "DIVISION", "RENVOYEE", false, -20, -16),
            ("P5", "D", "V1", "DIVISION", "EN_ATTENTE", true, -6, null),
            ("P6", "D2", "V3", "DIVISION", "EN_ATTENTE", true, -1, null),
        ];
        sql += string.Concat(affectations.Select(a =>
            $"INSERT INTO projet.affectation_projet (projet_id, entite_source_id, entite_cible_id, niveau_cible, statut, est_active, affecte_par_id, date_affectation, date_reponse, motif_reponse) " +
            $"VALUES ('{Id(a.Projet)}', '{Id(a.Source)}', '{Id(a.Cible)}', '{a.Niveau}', '{a.Statut}', {a.Active}, '{Id("dir")}', '{Instant(a.Le)}', {(a.Reponse is { } r ? $"'{Instant(r)}'" : "NULL")}, {(a.Statut == "RENVOYEE" ? "'Motif'" : "NULL")});\n"));

        // Validations (phase, valideur, ordre, décision, ouverte à J+x).
        (string Cle, string Phase, string Valideur, int Ordre, string Decision, int Le)[] validations =
        [
            ("vPh1a", "Ph1", "chefS11", 1, "APPROUVEE", -10),
            ("vPh1b", "Ph1", "chefV1", 2, "EN_ATTENTE", -3),
            ("vPh2", "Ph2", "chefS12", 1, "EN_ATTENTE", -8),
            ("vPh4", "Ph4", "chefV2", 1, "EN_ATTENTE", -1),
            ("vPh6", "Ph6", "dir2", 1, "EN_ATTENTE", -2),
        ];
        sql += string.Concat(validations.Select(v =>
            $"INSERT INTO planif.validation_phase (id, phase_id, valideur_id, ordre_niveau, decision, cree_le) VALUES ('{Id(v.Cle)}', '{Id(v.Phase)}', '{Id(v.Valideur)}', {v.Ordre}, '{v.Decision}', '{Instant(v.Le)}');\n"));

        (string Cle, string Projet, int Le, string Statut)[] jalons =
        [
            ("J0", "P1", 0, "A_VENIR"), ("J1", "P1", 10, "A_VENIR"), ("J8", "P1", 30, "A_VENIR"), ("J2", "P1", 45, "A_VENIR"), ("J3", "P1", 80, "A_VENIR"),
            ("J9", "P1", 90, "A_VENIR"), ("J4", "P1", 100, "A_VENIR"), ("J5", "P1", 5, "ATTEINT"), ("J6", "P1", -2, "A_VENIR"), ("J10", "P1", 15, "ANNULE"),
            ("J7", "P4", 20, "A_VENIR"), ("J11", "P6", 10, "A_VENIR"),
        ];
        sql += string.Concat(jalons.Select(j =>
            $"INSERT INTO projet.jalon (id, projet_id, libelle, date_prevue, statut) VALUES ('{Id(j.Cle)}', '{Id(j.Projet)}', '{j.Cle}', '{Jour(j.Le)}', '{j.Statut}');\n"));

        (string Cle, string Projet, string Type, int Proba, int Impact, string Statut)[] raid =
        [
            ("R1", "P1", "RISQUE", 5, 4, "OUVERT"), ("R2", "P1", "RISQUE", 3, 3, "OUVERT"), ("R3", "P1", "RISQUE", 4, 4, "CLOS"),
            ("A1", "P1", "ACTION", 5, 5, "OUVERT"), ("R4", "P4", "RISQUE", 3, 5, "EN_COURS"), ("R5", "P6", "RISQUE", 5, 5, "OUVERT"),
        ];
        sql += string.Concat(raid.Select(r =>
            $"INSERT INTO projet.element_raid (id, projet_id, type, titre, probabilite, impact, statut, responsable_id) VALUES ('{Id(r.Cle)}', '{Id(r.Projet)}', '{r.Type}', '{r.Cle}', {r.Proba}, {r.Impact}, '{r.Statut}', {(r.Cle == "R1" ? $"'{Id("a1")}'" : "NULL")});\n"));

        (string Cle, string Tache, string Projet, string Type, string Wf, string Statut, string Severite, int Le)[] tickets =
        [
            ("Va", "t1", "P1", "VULNERABILITE", "WF_VULNERABILITE", "IDENTIFIEE", "CRITIQUE", -5),
            ("Vb", "t1", "P1", "VULNERABILITE", "WF_VULNERABILITE", "IDENTIFIEE", "MAJEURE", -5),
            ("Vc", "t1", "P1", "VULNERABILITE", "WF_VULNERABILITE", "CORRIGEE", "BLOQUANTE", -5),
            ("Bg", "t1", "P1", "BUG", "WF_TICKET", "OUVERT", "CRITIQUE", -5),
            ("Vd", "t4", "P4", "VULNERABILITE", "WF_VULNERABILITE", "EN_CORRECTION", "BLOQUANTE", -2),
            ("Ve", "t6", "P6", "VULNERABILITE", "WF_VULNERABILITE", "IDENTIFIEE", "BLOQUANTE", -9),
        ];
        sql += string.Concat(tickets.Select(t =>
            $"INSERT INTO planif.ticket (id, tache_id, projet_id, numero, type_ticket_id, statut_id, titre, severite, rapporteur_id, assigne_id, cree_le) " +
            $"VALUES ('{Id(t.Cle)}', '{Id(t.Tache)}', '{Id(t.Projet)}', '{Code(t.Cle)}', (SELECT id FROM planif.type_ticket WHERE code = '{t.Type}'), {Statut(t.Wf, t.Statut)}, '{t.Cle}', '{t.Severite}', '{Id("dir")}', {(t.Cle == "Vd" ? $"'{Id("a2")}'" : "NULL")}, '{Instant(t.Le)}');\n"));

        // Tableau du chef de service (P8-T04) : t1 critique et confiée à a1 (reste 30 h), Bg bloquant en retard de 2 j ; Vd (P4, autre division) en retard de 1 j ;
        // Va n'est pas échu ; P2 a un membre (P1 et P4 n'en ont pas) ; feuilles soumises de a1 (8 h, il y a 4 j), de a2 (autre division) et de chefS11 (la sienne).
        var soumise = Guid.CreateVersion7();
        sql += $"""
            UPDATE planif.tache SET est_critique = true, responsable_id = '{Id("a1")}' WHERE id = '{Id("t1")}';
            UPDATE planif.tache SET est_critique = true WHERE id = '{Id("t4")}';
            UPDATE planif.ticket SET est_bloquant = true, date_echeance = '{Jour(-2)}' WHERE id = '{Id("Bg")}';
            UPDATE planif.ticket SET date_echeance = '{Jour(-1)}' WHERE id = '{Id("Vd")}';
            UPDATE planif.ticket SET date_echeance = '{Jour(1)}' WHERE id = '{Id("Va")}';
            INSERT INTO projet.membre_projet (projet_id, agent_id) VALUES ('{Id("P2")}', '{Id("a1")}');
            INSERT INTO temps.feuille_temps (id, agent_id, semaine_debut, statut, date_soumission) VALUES
              ('{soumise}', '{Id("a1")}', '{lundi.AddDays(-21):yyyy-MM-dd}', 'SOUMISE', '{Instant(-4)}'),
              ('{Guid.CreateVersion7()}', '{Id("a2")}', '{lundi.AddDays(-14):yyyy-MM-dd}', 'SOUMISE', '{Instant(-3)}'),
              ('{Guid.CreateVersion7()}', '{Id("chefS11")}', '{lundi.AddDays(-14):yyyy-MM-dd}', 'SOUMISE', '{Instant(-2)}');
            INSERT INTO temps.saisie_temps (feuille_id, agent_id, date_saisie, duree_h, categorie_id, projet_id, tache_id)
              VALUES ('{soumise}', '{Id("a1")}', '{lundi.AddDays(-21):yyyy-MM-dd}', 8, '{Id("cat")}', '{Id("P1")}', '{Id("t1")}');

            """;
        _ids["feuilleA1"] = soumise;

        await using var c = pg.Ouvrir();
        await c.OpenAsync();
        await new NpgsqlCommand(sql, c).ExecuteNonQueryAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private Perimetre Directeur => new(Id("dir"), RoleHierarchique.Directeur, [Chemin("D")], J);

    private Perimetre ChefV1 => new(Id("chefV1"), RoleHierarchique.ChefDivision, [Chemin("D", "V1")], J);

    private Perimetre ChefS11 => new(Id("chefS11"), RoleHierarchique.ChefService, [Chemin("D", "V1", "S11")], J);

    private Perimetre ChefV2 => new(Id("chefV2"), RoleHierarchique.ChefDivision, [Chemin("D", "V2")], J);

    private string Chemin(params string[] cles) => string.Join('.', cles.Select(k => Id(k).ToString("N")));

    private (GpDbContext Db, ReportingRepository Repo) Ouvrir()
    {
        var db = pg.Contexte();
        return (db, new ReportingRepository(db, new HorlogeFactice()));
    }

    [Fact]
    public async Task Synthese_portefeuille_par_statut_type_priorite_et_meteo()
    {
        var (db, repo) = Ouvrir();
        await using var _ = db;

        var s = await repo.SynthesePortefeuilleAsync(Directeur);

        s.Total.Should().Be(6, "P1 à P5 et P7 ; P6 est dans une autre direction");
        s.ParStatut.Should().BeEquivalentTo(new Dictionary<StatutProjet, int>
        {
            [StatutProjet.EnCours] = 3, [StatutProjet.Brouillon] = 1, [StatutProjet.EnAffectation] = 1, [StatutProjet.Cloture] = 1,
        });
        s.ParType.Should().BeEquivalentTo(new Dictionary<string, int> { [$"TA{_sfx}"] = 3, [$"TB{_sfx}"] = 3 });
        s.ParPriorite.Should().BeEquivalentTo(new Dictionary<Priorite, int>
        {
            [Priorite.Haute] = 2, [Priorite.Normale] = 2, [Priorite.Basse] = 1, [Priorite.Critique] = 1,
        });
        s.ParMeteo.Should().BeEquivalentTo(new Dictionary<Meteo, int> { [Meteo.Rouge] = 2, [Meteo.Orange] = 1, [Meteo.Vert] = 3 });

        var v1 = await repo.SynthesePortefeuilleAsync(ChefV1);
        v1.Total.Should().Be(5, "P1, P2, P3, P7 de la division + P5 qui attend sa réponse");
        v1.ParStatut.Should().BeEquivalentTo(new Dictionary<StatutProjet, int>
        {
            [StatutProjet.EnCours] = 2, [StatutProjet.Brouillon] = 1, [StatutProjet.EnAffectation] = 1, [StatutProjet.Cloture] = 1,
        });
        (await repo.SynthesePortefeuilleAsync(ChefV2)).Total.Should().Be(1);
    }

    [Fact]
    public async Task Comparatif_des_divisions_puis_des_services()
    {
        var (db, repo) = Ouvrir();
        await using var _ = db;

        var divisions = await repo.ComparerSousEntitesAsync(Directeur, Id("D"));

        // V1 : P1, P2, P3, P7 → avancement (40 + 80 + 0 + 100) / 4 = 55 ; estimé 60 + 10 = 70 ; consommé 50 + 12 = 62 ; reste 30 + 5 = 35.
        divisions.Should().Equal(
            new ComparatifEntite(Id("V1"), "E V1", NiveauEntite.Division, 4, 1, 55m, 70m, 62m, 35m),
            new ComparatifEntite(Id("V2"), "E V2", NiveauEntite.Division, 1, 1, 20m, 16m, 4m, 16m),
            new ComparatifEntite(Id("D"), "E D", NiveauEntite.Direction, 1, 0, 0m, 0m, 0m, 0m));
        divisions[0].EcartH.Should().Be(-8m);

        var services = await repo.ComparerSousEntitesAsync(ChefV1, Id("V1"));
        services.Should().Equal(
            new ComparatifEntite(Id("S11"), "E S11", NiveauEntite.Service, 1, 1, 40m, 60m, 50m, 30m),
            new ComparatifEntite(Id("S12"), "E S12", NiveauEntite.Service, 2, 0, 90m, 10m, 12m, 5m),
            new ComparatifEntite(Id("V1"), "E V1", NiveauEntite.Division, 1, 0, 0m, 0m, 0m, 0m));

        (await repo.ComparerSousEntitesAsync(ChefV1, Id("D"))).Should().BeEmpty("au-dessus du périmètre");
        (await repo.ComparerSousEntitesAsync(ChefV1, Id("V2"))).Should().BeEmpty("division sœur");
        (await repo.ComparerSousEntitesAsync(Directeur, Id("D2"))).Should().BeEmpty("autre direction");
    }

    [Fact]
    public async Task Drill_down_filtre_par_entite_sans_jamais_elargir_le_perimetre()
    {
        var (db, repo) = Ouvrir();
        await using var _ = db;
        var service = new ReportingService(repo, new EntiteOrganisationnelleRepository(db), new CalendrierRepository(db));

        var tout = await service.TableauDeBordDirecteurAsync(Directeur);
        var v1 = await service.TableauDeBordDirecteurAsync(Directeur, Id("V1"));

        tout.Fil.Should().Equal(new ElementFil(Id("D"), "E D"));
        v1.Fil.Should().Equal(new ElementFil(Id("D"), "E D"), new ElementFil(Id("V1"), "E V1"));
        v1.Divisions.Select(d => d.EntiteId).Should().Equal(Id("S11"), Id("S12"), Id("V1"));
        v1.Synthese.Total.Should().Be(5, "P1, P2, P3, P7 + P5 affecté à V1");
        tout.Synthese.Total.Should().BeGreaterThan(v1.Synthese.Total);

        var act = () => service.TableauDeBordDirecteurAsync(Directeur, Id("D2"));
        await act.Should().ThrowAsync<AccesRefuseException>("autre direction");
        var inconnue = () => service.TableauDeBordDirecteurAsync(Directeur, Guid.NewGuid());
        await inconnue.Should().ThrowAsync<AccesRefuseException>();
        var sœur = () => service.TableauDeBordDivisionAsync(ChefV1, Id("V2"));
        await sœur.Should().ThrowAsync<AccesRefuseException>("division sœur");
        var dessus = () => service.TableauDeBordDivisionAsync(ChefV1, Id("D"));
        await dessus.Should().ThrowAsync<AccesRefuseException>("au-dessus du périmètre");
    }

    [Fact]
    public async Task Charges_ecarts_et_retards()
    {
        var (db, repo) = Ouvrir();
        await using var _ = db;

        var charges = (await repo.ChargesEtEcartsAsync(Directeur)).ToDictionary(p => p.Id);
        charges.Keys.Should().BeEquivalentTo([Id("P1"), Id("P2"), Id("P3"), Id("P4"), Id("P5"), Id("P7")]);
        Verifier(charges[Id("P1")], 60m, 50m, 30m, -10m, 1);
        Verifier(charges[Id("P2")], 10m, 12m, 5m, 2m, 0);
        Verifier(charges[Id("P4")], 16m, 4m, 16m, -12m, 0);
        Verifier(charges[Id("P3")], 0m, 0m, 0m, 0m, 0);

        var retards = await repo.RetardsAsync(Directeur);
        retards.Select(p => p.Code).Should().Equal(Code("P1"), Code("P2"), Code("P4"));
        retards.Select(p => p.JoursDeRetard(J)).Should().Equal(10, 0, 3);
        retards.Select(p => p.EstEnDepassement).Should().Equal(false, true, false);

        (await repo.RetardsAsync(ChefV1)).Select(p => p.Code).Should().Equal(Code("P1"), Code("P2"));
        (await repo.RetardsAsync(ChefV2)).Select(p => p.Code).Should().Equal(Code("P4"));
    }

    [Fact]
    public async Task Affectations_en_attente_et_delais_d_affectation()
    {
        var (db, repo) = Ouvrir();
        await using var _ = db;

        var attente = await repo.AffectationsEnAttenteAsync(Directeur);
        attente.Should().ContainSingle();
        attente[0].ProjetId.Should().Be(Id("P5"));
        attente[0].EntiteCibleId.Should().Be(Id("V1"));
        attente[0].JoursDAttente.Should().Be(6);
        (await repo.AffectationsEnAttenteAsync(ChefV1)).Select(a => a.ProjetId).Should().Equal(Id("P5"));
        (await repo.AffectationsEnAttenteAsync(ChefV2)).Should().BeEmpty();

        // V1 : P1 en 2 j (ANNULEE de P3 ignorée) + P5 en attente ; S11 : P1 en 1 j ; V2 : P5 renvoyé en 4 j, P4 accepté en 5 j.
        // Ordre par chemin ltree : les Guid v7 d'une même milliseconde ne sont pas ordonnés, d'où une comparaison sans ordre.
        (await repo.DelaisAffectationAsync(Directeur)).Should().BeEquivalentTo(
        [
            new DelaiAffectation(Id("V1"), "E V1", 1, 1, 2m, 2),
            new DelaiAffectation(Id("S11"), "E S11", 0, 1, 1m, 1),
            new DelaiAffectation(Id("V2"), "E V2", 0, 2, 4.5m, 5),
        ]);
        (await repo.DelaisAffectationAsync(ChefV1)).Select(d => d.EntiteId).Should().BeEquivalentTo([Id("V1"), Id("S11")]);
        (await repo.DelaisAffectationAsync(ChefV2)).Should().Equal(new DelaiAffectation(Id("V2"), "E V2", 0, 2, 4.5m, 5));
    }

    [Fact]
    public async Task Validations_en_attente_jalons_risques_et_vulnerabilites()
    {
        var (db, repo) = Ouvrir();
        await using var _ = db;

        var validations = await repo.ValidationsEnAttenteAsync(Directeur);
        validations.Select(v => (v.ValidationId, v.ValideurId, v.OrdreNiveau, v.JoursDAttente)).Should().Equal(
            (Id("vPh1b"), Id("chefV1"), (short)2, 3),
            (Id("vPh4"), Id("chefV2"), (short)1, 1));
        (await repo.ValidationsEnAttenteAsync(ChefV1)).Select(v => v.ValidationId).Should().Equal(Id("vPh1b"));

        var jalons = await repo.JalonsAEcheanceAsync(Directeur);
        jalons.Select(j => (j.Libelle, j.JoursRestants, j.Horizon)).Should().Equal(
            ("J0", 0, 30), ("J1", 10, 30), ("J7", 20, 30), ("J8", 30, 30), ("J2", 45, 60), ("J3", 80, 90), ("J9", 90, 90));
        (await repo.JalonsAEcheanceAsync(ChefV2)).Select(j => j.Libelle).Should().Equal("J7");

        var risques = await repo.RisquesCritiquesAsync(Directeur);
        risques.Select(r => (r.RisqueId, r.Criticite)).Should().Equal((Id("R1"), (short)20), (Id("R4"), (short)15));
        risques[0].ResponsableNom.Should().Be("Noma1 P");
        (await repo.RisquesCritiquesAsync(ChefV1)).Select(r => r.RisqueId).Should().Equal(Id("R1"));

        var vulnerabilites = await repo.VulnerabilitesCritiquesAsync(Directeur);
        vulnerabilites.Select(v => (v.TicketId, v.Severite, v.Statut)).Should().Equal(
            (Id("Vd"), Severite.Bloquante, "En correction"),
            (Id("Va"), Severite.Critique, "Identifiée"));
        vulnerabilites[0].AssigneNom.Should().Be("Noma2 P");
        (await repo.VulnerabilitesCritiquesAsync(ChefV1)).Select(v => v.TicketId).Should().Equal(Id("Va"));
    }

    [Theory]
    [InlineData("chefV1", "V1", new[] { "P4", "P6" }, new[] { "V2", "S21", "D2", "V3" })]
    [InlineData("chefV2", "V2", new[] { "P1", "P2", "P3", "P5", "P6", "P7" }, new[] { "V1", "S11", "S12", "D2", "V3" })]
    public async Task Un_chef_de_division_ne_recoit_aucune_ligne_d_une_autre_division(string chef, string division, string[] projetsInterdits, string[] entitesInterdites)
    {
        var (db, repo) = Ouvrir();
        await using var _ = db;
        var p = new Perimetre(Id(chef), RoleHierarchique.ChefDivision, [Chemin("D", division)], J);

        var projets = new List<Guid>();
        var entites = new List<Guid>();
        projets.AddRange((await repo.ChargesEtEcartsAsync(p)).Select(x => x.Id));
        projets.AddRange((await repo.RetardsAsync(p)).Select(x => x.Id));
        entites.AddRange((await repo.ComparerSousEntitesAsync(p, Id(division))).Select(x => x.EntiteId));
        foreach (var a in await repo.AffectationsEnAttenteAsync(p))
        {
            projets.Add(a.ProjetId);
            entites.Add(a.EntiteCibleId);
        }

        entites.AddRange((await repo.DelaisAffectationAsync(p)).Select(x => x.EntiteId));
        projets.AddRange((await repo.ValidationsEnAttenteAsync(p)).Select(x => x.ProjetId));
        projets.AddRange((await repo.JalonsAEcheanceAsync(p)).Select(x => x.ProjetId));
        projets.AddRange((await repo.RisquesCritiquesAsync(p)).Select(x => x.ProjetId));
        projets.AddRange((await repo.VulnerabilitesCritiquesAsync(p)).Select(x => x.ProjetId));

        projets.Should().NotBeEmpty().And.NotContain(projetsInterdits.Select(Id));
        entites.Should().NotBeEmpty().And.NotContain(entitesInterdites.Select(Id));
        (await repo.SynthesePortefeuilleAsync(p)).Total.Should().Be((await repo.ChargesEtEcartsAsync(p)).Count, "la synthèse compte les mêmes projets");
    }

    [Fact]
    public async Task Tableau_du_chef_de_service_ne_voit_que_son_service()
    {
        var (db, repo) = Ouvrir();
        await using var _ = db;

        (await repo.EquipesAConstituerAsync(ChefS11)).Select(e => e.ProjetId).Should().Equal(Id("P1"));
        // P2 a un membre ; P3, P5 et P7 ne sont pas en cours.
        (await repo.EquipesAConstituerAsync(Directeur)).Select(e => e.ProjetId).Should().Equal(Id("P1"), Id("P4"));

        // a1 : t1 (reste 30 h) ; t2 est terminée. chefS11 n'a aucune tâche. a2 (S21) n'apparaît pas.
        (await repo.ChargeParAgentAsync(ChefS11)).Select(c => (c.AgentId, c.NbTaches, c.ResteH)).Should().BeEquivalentTo(
            [(Id("a1"), 1, 30m), (Id("chefS11"), 0, 0m)]);

        var feuilles = await repo.FeuillesAValiderAsync(ChefS11);
        feuilles.Should().ContainSingle("la feuille de a2 est hors service et celle du chef n'est pas à lui de la valider");
        (feuilles[0].FeuilleId, feuilles[0].AgentId, feuilles[0].TotalH, feuilles[0].JoursDAttente).Should().Be((Id("feuilleA1"), Id("a1"), 8m, 4));
        (await repo.FeuillesAValiderAsync(ChefV2)).Select(f => f.AgentId).Should().Equal(Id("a2"));

        var taches = await repo.TachesBloqueesOuCritiquesAsync(ChefS11);
        taches.Select(t => (t.TacheId, t.EstCritique, t.NbTicketsBloquants, t.ResponsableNom)).Should().Equal((Id("t1"), true, 1, "Noma1 P"));
        (await repo.TachesBloqueesOuCritiquesAsync(Directeur)).Select(t => t.TacheId).Should().Equal(Id("t1"), Id("t4"));

        var tickets = await repo.TicketsEnRetardAsync(ChefS11);
        tickets.Select(t => (t.TicketId, t.JoursDeRetard)).Should().Equal((Id("Bg"), 2));
        (await repo.TicketsEnRetardAsync(Directeur)).Select(t => (t.TicketId, t.JoursDeRetard)).Should().Equal((Id("Bg"), 2), (Id("Vd"), 1));
        (await repo.TicketsEnRetardAsync(ChefV2)).Select(t => t.TicketId).Should().Equal(Id("Vd"));
    }

    [Fact]
    public async Task Chaque_requete_repond_en_moins_de_300_ms()
    {
        var (db, repo) = Ouvrir();
        await using var _ = db;
        var requetes = new Dictionary<string, Func<Task>>
        {
            ["synthèse"] = () => repo.SynthesePortefeuilleAsync(Directeur),
            ["comparatif"] = () => repo.ComparerSousEntitesAsync(Directeur, Id("D")),
            ["charges"] = () => repo.ChargesEtEcartsAsync(Directeur),
            ["retards"] = () => repo.RetardsAsync(Directeur),
            ["affectations"] = () => repo.AffectationsEnAttenteAsync(Directeur),
            ["délais"] = () => repo.DelaisAffectationAsync(Directeur),
            ["validations"] = () => repo.ValidationsEnAttenteAsync(Directeur),
            ["jalons"] = () => repo.JalonsAEcheanceAsync(Directeur),
            ["risques"] = () => repo.RisquesCritiquesAsync(Directeur),
            ["vulnérabilités"] = () => repo.VulnerabilitesCritiquesAsync(Directeur),
            ["équipes"] = () => repo.EquipesAConstituerAsync(Directeur),
            ["charge agents"] = () => repo.ChargeParAgentAsync(Directeur),
            ["feuilles"] = () => repo.FeuillesAValiderAsync(Directeur),
            ["tâches"] = () => repo.TachesBloqueesOuCritiquesAsync(Directeur),
            ["tickets"] = () => repo.TicketsEnRetardAsync(Directeur),
        };

        foreach (var (nom, requete) in requetes)
        {
            await requete(); // première exécution : compilation de la requête EF, hors mesure
            var chrono = Stopwatch.StartNew();
            await requete();
            chrono.Stop();
            chrono.ElapsedMilliseconds.Should().BeLessThan(300, nom);
        }
    }

    private static void Verifier(ProjetReporting p, decimal estime, decimal consomme, decimal reste, decimal ecart, int tachesEnRetard)
    {
        p.EstimeH.Should().Be(estime, p.Code);
        p.ConsommeH.Should().Be(consomme, p.Code);
        p.ResteH.Should().Be(reste, p.Code);
        p.EcartH.Should().Be(ecart, p.Code);
        p.TachesEnRetard.Should().Be(tachesEnRetard, p.Code);
    }
}
