using FluentAssertions;
using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Projets;
using Gprojet.Backend.Repositories;
using Gprojet.Backend.Repositories.Reporting;
using Npgsql;

namespace Gprojet.Backend.Tests.Integration;

/// <summary>
/// Requêtes du tableau de bord de l'agent (P8-T05), J = 15/06/2095 (mercredi, semaine du 13/06). Service S : agents a et b, chef c ; projet P (S, EN_COURS)
/// dont a et b sont membres, projet Q (S) dont a n'est pas membre.
/// Tâches : ta1 (a, HAUTE, J+5), ta2 (a, CRITIQUE, sans date), ta3 (a, terminée), tb (b), tq (a, sur Q : invisible pour lui).
/// Tickets : k1 (a, BASSE), k2 (a, HAUTE rang 2, bloquant, J-1), k3 (a, HAUTE rang 1), k4 (a, terminé), k5 (b).
/// Saisies : a 4 h + 3 h cette semaine (une feuille brouillon), 8 h la semaine précédente ; b 5 h cette semaine.
/// </summary>
[Collection(PgTestGroupe.Nom)]
[Trait("Category", "Integration")]
public sealed class ReportingAgentRequetesTests(PgTestFixture pg) : IAsyncLifetime
{
    private static readonly DateOnly J = new(2095, 6, 15);
    private readonly string _sfx = Guid.NewGuid().ToString("N")[..8];
    private readonly Dictionary<string, Guid> _ids = [];

    private Guid Id(string cle) => _ids.TryGetValue(cle, out var id) ? id : _ids[cle] = Guid.CreateVersion7();

    private static string Jour(int decalage) => J.AddDays(decalage).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);

    public async Task InitializeAsync()
    {
        var chemin = Id("S").ToString("N");
        var sql = $"""
            INSERT INTO org.entite_organisationnelle (id, code, libelle, niveau, chemin) VALUES ('{Id("S")}', 'AG{_sfx}', 'Service', 'SERVICE', '{chemin}');
            INSERT INTO org.agent (id, matricule, nom, prenom, email, entite_id, capacite_hebdo_h) VALUES
              ('{Id("a")}', 'GA{_sfx}', 'Alami', 'A', 'a{_sfx}@x.ma', '{Id("S")}', 40),
              ('{Id("b")}', 'GB{_sfx}', 'Berrada', 'B', 'b{_sfx}@x.ma', '{Id("S")}', 40),
              ('{Id("c")}', 'GC{_sfx}', 'Chraibi', 'C', 'c{_sfx}@x.ma', '{Id("S")}', 40);
            UPDATE org.entite_organisationnelle SET responsable_id = '{Id("c")}' WHERE id = '{Id("S")}';
            INSERT INTO projet.type_projet (id, code, libelle) VALUES ('{Id("T")}', 'TA{_sfx}', 'T');
            INSERT INTO temps.categorie_activite (id, code, libelle, est_projet) VALUES ('{Id("cat")}', 'GC{_sfx}', 'Projet', true);
            INSERT INTO projet.projet (id, code, intitule, type_projet_id, createur_id, entite_creatrice_id, entite_porteuse_id, chemin_entite, statut) VALUES
              ('{Id("P")}', 'P-{_sfx}', 'Projet P', '{Id("T")}', '{Id("c")}', '{Id("S")}', '{Id("S")}', '{chemin}', 'EN_COURS'),
              ('{Id("Q")}', 'Q-{_sfx}', 'Projet Q', '{Id("T")}', '{Id("c")}', '{Id("S")}', '{Id("S")}', '{chemin}', 'EN_COURS');
            INSERT INTO projet.membre_projet (projet_id, agent_id) VALUES ('{Id("P")}', '{Id("a")}'), ('{Id("P")}', '{Id("b")}');
            INSERT INTO planif.phase (id, projet_id, nom, ordre, statut) VALUES ('{Id("PhP")}', '{Id("P")}', 'P', 1, 'EN_COURS'), ('{Id("PhQ")}', '{Id("Q")}', 'Q', 1, 'EN_COURS');

            """;

        static string Statut(string wf, string code) =>
            $"(SELECT s.id FROM planif.statut_workflow s JOIN planif.workflow w ON w.id = s.workflow_id WHERE w.code = '{wf}' AND s.code = '{code}')";
        (string Cle, string Phase, string Projet, string Statut, string Prio, string Resp, string Fin, string Reste)[] taches =
        [
            ("ta1", "PhP", "P", "A_FAIRE", "HAUTE", "a", $"'{Jour(5)}'", "16"),
            ("ta2", "PhP", "P", "A_FAIRE", "CRITIQUE", "a", "NULL", "8"),
            ("ta3", "PhP", "P", "TERMINEE", "CRITIQUE", "a", "NULL", "0"),
            ("tb", "PhP", "P", "A_FAIRE", "CRITIQUE", "b", "NULL", "8"),
            ("tq", "PhQ", "Q", "A_FAIRE", "CRITIQUE", "a", "NULL", "8"),
        ];
        sql += string.Concat(taches.Select(t =>
            $"INSERT INTO planif.tache (id, phase_id, projet_id, code_wbs, titre, ordre, statut_id, priorite, responsable_id, date_fin_prevue, reste_a_faire_h) " +
            $"VALUES ('{Id(t.Cle)}', '{Id(t.Phase)}', '{Id(t.Projet)}', '1.{t.Cle}', '{t.Cle}', 1, {Statut("WF_TACHE", t.Statut)}, '{t.Prio}', '{Id(t.Resp)}', {t.Fin}, {t.Reste});\n"));

        (string Cle, string Statut, string Prio, int Rang, string Assigne, bool Bloquant, string Echeance)[] tickets =
        [
            ("k1", "OUVERT", "BASSE", 1, "a", false, "NULL"),
            ("k2", "OUVERT", "HAUTE", 2, "a", true, $"'{Jour(-1)}'"),
            ("k3", "OUVERT", "HAUTE", 1, "a", false, "NULL"),
            ("k4", "TERMINE", "CRITIQUE", 1, "a", false, "NULL"),
            ("k5", "OUVERT", "CRITIQUE", 1, "b", false, "NULL"),
        ];
        sql += string.Concat(tickets.Select(k =>
            $"INSERT INTO planif.ticket (id, tache_id, projet_id, numero, type_ticket_id, statut_id, titre, priorite, rang, rapporteur_id, assigne_id, est_bloquant, date_echeance) " +
            $"VALUES ('{Id(k.Cle)}', '{Id("ta1")}', '{Id("P")}', '{k.Cle}-{_sfx}', (SELECT id FROM planif.type_ticket WHERE code = 'BUG'), {Statut("WF_TICKET", k.Statut)}, '{k.Cle}', '{k.Prio}', {k.Rang}, '{Id("c")}', '{Id(k.Assigne)}', {k.Bloquant}, {k.Echeance});\n"));

        var lundi = J.AddDays(-2);
        (string Agent, int Semaine, string Statut, decimal[] Heures)[] feuilles =
        [
            ("a", 0, "BROUILLON", [4m, 3m]),
            ("a", -1, "VALIDEE", [8m]),
            ("b", 0, "SOUMISE", [5m]),
        ];
        foreach (var f in feuilles)
        {
            var feuille = Guid.CreateVersion7();
            var debut = lundi.AddDays(7 * f.Semaine);
            sql += $"INSERT INTO temps.feuille_temps (id, agent_id, semaine_debut, statut) VALUES ('{feuille}', '{Id(f.Agent)}', '{debut:yyyy-MM-dd}', '{f.Statut}');\n";
            sql += string.Concat(f.Heures.Select((h, i) =>
                $"INSERT INTO temps.saisie_temps (feuille_id, agent_id, date_saisie, duree_h, categorie_id, projet_id) VALUES ('{feuille}', '{Id(f.Agent)}', '{debut.AddDays(i):yyyy-MM-dd}', {h}, '{Id("cat")}', '{Id("P")}');\n"));
        }

        await using var c = pg.Ouvrir();
        await c.OpenAsync();
        await new NpgsqlCommand(sql, c).ExecuteNonQueryAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private Perimetre Agent(string cle) => new(Id(cle), RoleHierarchique.Agent, [], J);

    private static ReportingRepository Repo(GpDbContext db) => new(db, new HorlogeFactice());

    [Fact]
    public async Task Taches_de_l_agent_par_priorite_sans_les_terminees_ni_celles_des_autres()
    {
        await using var db = pg.Contexte();

        var taches = await Repo(db).MesTachesAsync(Agent("a"));

        taches.Select(t => (t.TacheId, t.Priorite, t.ResteH)).Should().Equal((Id("ta2"), Priorite.Critique, 8m), (Id("ta1"), Priorite.Haute, 16m));
        (await Repo(db).MesTachesAsync(Agent("b"))).Select(t => t.TacheId).Should().Equal(Id("tb"));
        (await Repo(db).MesTachesAsync(Agent("c"))).Should().BeEmpty();
    }

    [Fact]
    public async Task Tickets_de_l_agent_par_priorite_puis_rang()
    {
        await using var db = pg.Contexte();

        var tickets = await Repo(db).MesTicketsAsync(Agent("a"));

        tickets.Select(k => k.TicketId).Should().Equal(Id("k3"), Id("k2"), Id("k1"));
        tickets[1].EstBloquant.Should().BeTrue();
        (await Repo(db).MesTicketsAsync(Agent("b"))).Select(k => k.TicketId).Should().Equal(Id("k5"));
    }

    [Fact]
    public async Task Temps_de_la_semaine_ne_compte_que_les_saisies_de_l_agent_sur_la_semaine_courante()
    {
        await using var db = pg.Contexte();

        var a = await Repo(db).TempsDeLaSemaineAsync(Agent("a"));
        (a.Debut, a.SaisiH, a.CapaciteHebdoH).Should().Be((J.AddDays(-2), 7m, 40m));
        (await Repo(db).TempsDeLaSemaineAsync(Agent("b"))).SaisiH.Should().Be(5m);
        (await Repo(db).TempsDeLaSemaineAsync(Agent("c"))).SaisiH.Should().Be(0m);
    }
}
