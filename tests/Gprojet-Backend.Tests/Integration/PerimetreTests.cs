using FluentAssertions;
using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Organisation;
using Gprojet.Backend.Entities.Planification;
using Gprojet.Backend.Entities.Projets;
using Gprojet.Backend.Entities.Temps;
using Gprojet.Backend.Repositories;
using Gprojet.Backend.Repositories.Organisation;
using Gprojet.Backend.Services.Organisation;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Gprojet.Backend.Tests.Integration;

/// <summary>
/// Périmètre sur les données de démo (04-donnees-demo.sql) : un projet complet (phase, tâche, ticket) par entité,
/// plus un projet dans une autre direction (DEXT, « à côté » du directeur) et un projet à la racine ltree (« au-dessus »).
/// A0009 (agent du service web) est membre du projet du service réseaux.
/// </summary>
[Collection(PgTestGroupe.Nom)]
[Trait("Category", "Integration")]
public sealed class PerimetreTests(PgTestFixture pg) : IAsyncLifetime
{
    private static readonly DateOnly Jour = new(2026, 10, 16); // aucune délégation de démo active

    private string _chaine = null!;

    public async Task InitializeAsync()
    {
        _chaine = await pg.ChaineDemoAsync();
        await using var c = new NpgsqlConnection(_chaine);
        await c.OpenAsync();
        await new NpgsqlCommand(DonneesSql, c).ExecuteNonQueryAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    // Matrice : 4 rôles × (au-dessus / à côté / en dessous). Le code projet est « PRJ-<code entité> ».
    [Theory]
    [InlineData("A0001", RoleHierarchique.Directeur, "PRJ-RACINE", false)] // au-dessus : racine ltree, hors de la direction
    [InlineData("A0001", RoleHierarchique.Directeur, "PRJ-DEXT", false)] // à côté : autre direction
    [InlineData("A0001", RoleHierarchique.Directeur, "PRJ-SRV-INF-RES", true)] // en dessous : service d'une division
    [InlineData("A0002", RoleHierarchique.ChefDivision, "PRJ-DND", false)] // au-dessus : direction
    [InlineData("A0002", RoleHierarchique.ChefDivision, "PRJ-DIV-INF", false)] // à côté : division sœur
    [InlineData("A0002", RoleHierarchique.ChefDivision, "PRJ-SRV-APP-MET", true)] // en dessous : service de sa division
    [InlineData("A0008", RoleHierarchique.ChefService, "PRJ-DIV-APP", false)] // au-dessus : sa division
    [InlineData("A0008", RoleHierarchique.ChefService, "PRJ-SRV-APP-MET", false)] // à côté : service frère
    [InlineData("A0008", RoleHierarchique.ChefService, "PRJ-SRV-APP-WEB", true)] // en dessous : son service
    [InlineData("A0009", RoleHierarchique.Agent, "PRJ-SRV-APP-WEB", false)] // au-dessus : son service, sans en être membre
    [InlineData("A0009", RoleHierarchique.Agent, "PRJ-SRV-APP-MET", false)] // à côté : service frère
    [InlineData("A0009", RoleHierarchique.Agent, "PRJ-SRV-INF-RES", true)] // en dessous : ses projets (membre)
    public async Task Matrice_des_12_cas(string matricule, RoleHierarchique role, string projet, bool visible)
    {
        await using var db = Contexte();
        var perimetre = await CalculerAsync(db, matricule, Jour);

        perimetre.Role.Should().Be(role);
        var attendu = visible ? 1 : 0;
        (await db.Set<Projet>().DansPerimetre(perimetre).CountAsync(p => p.Code == projet)).Should().Be(attendu, "projet");
        (await db.Set<Phase>().DansPerimetre(perimetre).CountAsync(x => x.Projet.Code == projet)).Should().Be(attendu, "phase");
        (await db.Set<Tache>().DansPerimetre(perimetre).CountAsync(x => x.Projet.Code == projet)).Should().Be(attendu, "tâche");
        (await db.Set<Ticket>().DansPerimetre(perimetre).CountAsync(x => x.Projet.Code == projet)).Should().Be(attendu, "ticket");
    }

    [Fact]
    public async Task Directeur_voit_tous_les_projets_de_sa_direction_et_rien_d_autre()
    {
        await using var db = Contexte();
        var perimetre = await CalculerAsync(db, "A0001", Jour);

        var codes = await db.Set<Projet>().DansPerimetre(perimetre).Select(p => p.Code).ToListAsync();

        codes.Should().HaveCount(10).And.NotContain(["PRJ-DEXT", "PRJ-RACINE"]);
        db.Set<Projet>().DansPerimetre(perimetre).ToQueryString().Should().Contain("p.chemin_entite::ltree <@", "filtre traduit en SQL (index GiST), pas évalué côté client");
    }

    [Fact]
    public async Task Agent_membre_d_un_projet_d_un_autre_service_ne_voit_que_ce_projet()
    {
        await using var db = Contexte();
        var perimetre = await CalculerAsync(db, "A0009", Jour);

        perimetre.Chemins.Should().BeEmpty();
        (await db.Set<Projet>().DansPerimetre(perimetre).Select(p => p.Code).ToListAsync()).Should().Equal("PRJ-SRV-INF-RES");
        (await db.Set<Ticket>().DansPerimetre(perimetre).Select(t => t.Projet.Code).ToListAsync()).Should().Equal("PRJ-SRV-INF-RES");
    }

    [Fact]
    public async Task Membre_dont_la_periode_est_terminee_ne_voit_plus_le_projet()
    {
        await using var db = Contexte();
        var perimetre = await CalculerAsync(db, "A0009", new DateOnly(2027, 1, 1)); // membre jusqu'au 31/12/2026

        (await db.Set<Projet>().DansPerimetre(perimetre).AnyAsync()).Should().BeFalse();
    }

    [Theory]
    [InlineData("2026-03-02", true)] // premier jour de l'intérim
    [InlineData("2026-03-31", true)] // dernier jour
    [InlineData("2026-03-01", false)] // avant
    [InlineData("2026-04-01", false)] // après
    public async Task Delegation_donne_le_perimetre_du_delegant_uniquement_pendant_ses_dates(string date, bool active)
    {
        await using var db = Contexte();
        var perimetre = await CalculerAsync(db, "A0008", DateOnly.Parse(date, System.Globalization.CultureInfo.InvariantCulture)); // intérim de DIV-APP

        perimetre.Role.Should().Be(RoleHierarchique.ChefService, "la délégation n'élève pas le rôle");
        var codes = await db.Set<Projet>().DansPerimetre(perimetre).Select(p => p.Code).ToListAsync();
        if (active)
        {
            codes.Should().BeEquivalentTo(["PRJ-DIV-APP", "PRJ-SRV-APP-WEB", "PRJ-SRV-APP-MET"]);
        }
        else
        {
            codes.Should().Equal("PRJ-SRV-APP-WEB");
        }
    }

    [Fact]
    public async Task Delegataire_simple_agent_hors_dates_n_a_aucun_droit()
    {
        await using var db = Contexte();
        var perimetre = await CalculerAsync(db, "A0003", new DateOnly(2026, 7, 16)); // délégation DND du 01/07 au 15/07

        perimetre.Chemins.Should().HaveCount(1, "seule sa propre division reste");
        (await db.Set<Projet>().DansPerimetre(perimetre).CountAsync(p => p.Code == "PRJ-DND" || p.Code == "PRJ-DIV-APP")).Should().Be(0);
    }

    [Fact]
    public async Task Delegation_revoquee_ou_delegant_remplace_ne_donne_aucun_droit()
    {
        await using var db = Contexte();
        var a0008 = await IdAsync(db, "A0008");
        (await CalculerAsync(db, "A0008", new DateOnly(2026, 3, 15))).Chemins.Should().HaveCount(2);

        await using var c = new NpgsqlConnection(_chaine);
        await c.OpenAsync();
        await using var tx = await c.BeginTransactionAsync();
        await new NpgsqlCommand($"UPDATE org.delegation SET est_supprime = true WHERE delegataire_id = '{a0008}'", c, tx).ExecuteNonQueryAsync();
        await using (var db2 = new GpDbContext(new DbContextOptionsBuilder<GpDbContext>().UseNpgsql(c).Options))
        {
            await db2.Database.UseTransactionAsync(tx);
            (await CalculerAsync(db2, "A0008", new DateOnly(2026, 3, 15))).Chemins.Should().HaveCount(1, "délégation révoquée");
        }

        await new NpgsqlCommand($"UPDATE org.delegation SET est_supprime = false WHERE delegataire_id = '{a0008}'", c, tx).ExecuteNonQueryAsync();
        await new NpgsqlCommand("UPDATE org.entite_organisationnelle SET responsable_id = (SELECT id FROM org.agent WHERE matricule = 'A0005') WHERE code = 'DIV-APP'", c, tx).ExecuteNonQueryAsync();
        await using (var db3 = new GpDbContext(new DbContextOptionsBuilder<GpDbContext>().UseNpgsql(c).Options))
        {
            await db3.Database.UseTransactionAsync(tx);
            (await CalculerAsync(db3, "A0008", new DateOnly(2026, 3, 15))).Chemins.Should().HaveCount(1, "le délégant ne dirige plus l'entité");
        }

        await tx.RollbackAsync();
    }

    [Fact]
    public async Task Saisies_auteur_agents_et_projets_du_perimetre()
    {
        await using var db = Contexte();

        var agent = await CalculerAsync(db, "A0009", Jour);
        (await db.Set<SaisieTemps>().DansPerimetre(agent).Select(s => s.Agent.Matricule).ToListAsync())
            .Should().OnlyContain(m => m == "A0009").And.HaveCount(1, "un membre ne voit pas les saisies des autres membres");

        var chefReseaux = await CalculerAsync(db, "A0014", Jour);
        (await db.Set<SaisieTemps>().DansPerimetre(chefReseaux).Select(s => s.Agent.Matricule).ToListAsync())
            .Should().BeEquivalentTo(["A0009", "A0016"], "saisie sur un projet du service + saisie hors projet d'un agent du service");

        var directeur = await CalculerAsync(db, "A0001", Jour);
        (await db.Set<SaisieTemps>().DansPerimetre(directeur).CountAsync()).Should().Be(3);
    }

    [Fact]
    public async Task Perimetre_courant_est_celui_de_l_utilisateur_a_la_date_du_jour()
    {
        await using var db = Contexte();
        var service = new PerimetreService(new EntiteOrganisationnelleRepository(db),
            new UtilisateurFactice { Id = await IdAsync(db, "A0002") }, new HorlogeFactice());

        var perimetre = await ((IPerimetreCourant)service).ObtenirAsync();

        perimetre.Role.Should().Be(RoleHierarchique.ChefDivision);
        perimetre.Date.Should().Be(Jour);
        (await ((IPerimetreCourant)service).ObtenirAsync()).Should().BeSameAs(perimetre, "calcul unique par requête");
    }

    private GpDbContext Contexte() => new(new DbContextOptionsBuilder<GpDbContext>().UseNpgsql(_chaine).Options);

    private static Task<Guid> IdAsync(GpDbContext db, string matricule) =>
        db.Set<Agent>().Where(a => a.Matricule == matricule).Select(a => a.Id).SingleAsync();

    private static async Task<Perimetre> CalculerAsync(GpDbContext db, string matricule, DateOnly jour) =>
        await new PerimetreService(new EntiteOrganisationnelleRepository(db), new UtilisateurFactice(), new HorlogeFactice())
            .CalculerAsync(await IdAsync(db, matricule), jour);

    // Idempotent : la base de démo est partagée par les tests de la classe.
    private const string DonneesSql = """
        DO $$
        BEGIN
          IF EXISTS (SELECT 1 FROM projet.projet WHERE code = 'PRJ-DND') THEN RETURN; END IF;

          INSERT INTO org.entite_organisationnelle (id, code, libelle, niveau, chemin)
          VALUES ('00000000-0000-7000-8000-0000000000ff', 'DEXT', 'Autre direction', 'DIRECTION', '000000000000700080000000000000ff');

          INSERT INTO projet.projet (code, intitule, type_projet_id, createur_id, entite_creatrice_id, entite_porteuse_id, chemin_entite)
          SELECT 'PRJ-' || e.code, 'Projet ' || e.code, (SELECT id FROM projet.type_projet WHERE code = 'DEV'),
                 (SELECT id FROM org.agent WHERE matricule = 'A0001'), e.id, e.id, e.chemin
          FROM org.entite_organisationnelle e;

          INSERT INTO projet.projet (code, intitule, type_projet_id, createur_id, entite_creatrice_id, chemin_entite)
          SELECT 'PRJ-RACINE', 'Projet racine', (SELECT id FROM projet.type_projet WHERE code = 'DEV'), a.id, a.entite_id, ''
          FROM org.agent a WHERE a.matricule = 'A0001';

          INSERT INTO planif.phase (projet_id, nom, ordre) SELECT id, 'Phase 1', 1 FROM projet.projet;

          INSERT INTO planif.tache (phase_id, projet_id, code_wbs, titre, ordre, statut_id)
          SELECT ph.id, ph.projet_id, '1.1', 'Tâche', 1,
                 (SELECT s.id FROM planif.statut_workflow s JOIN planif.workflow w ON w.id = s.workflow_id WHERE w.code = 'WF_TACHE' AND s.est_initial)
          FROM planif.phase ph;

          INSERT INTO planif.ticket (tache_id, projet_id, numero, type_ticket_id, statut_id, titre, rapporteur_id)
          SELECT t.id, t.projet_id, p.code || '-T1', (SELECT id FROM planif.type_ticket ORDER BY code LIMIT 1),
                 (SELECT s.id FROM planif.statut_workflow s JOIN planif.workflow w ON w.id = s.workflow_id WHERE w.code = 'WF_TICKET' AND s.est_initial),
                 'Ticket', p.createur_id
          FROM planif.tache t JOIN projet.projet p ON p.id = t.projet_id;

          INSERT INTO projet.membre_projet (projet_id, agent_id, date_debut, date_fin)
          SELECT p.id, a.id, DATE '2026-01-01', DATE '2026-12-31'
          FROM projet.projet p, org.agent a WHERE p.code = 'PRJ-SRV-INF-RES' AND a.matricule = 'A0009';

          INSERT INTO temps.feuille_temps (agent_id, semaine_debut)
          SELECT id, DATE '2026-10-12' FROM org.agent WHERE matricule IN ('A0009', 'A0016', 'A0010');

          -- A0009 sur le projet réseaux ; A0016 (réseaux) et A0010 (web) hors projet.
          INSERT INTO temps.saisie_temps (feuille_id, agent_id, date_saisie, duree_h, categorie_id, projet_id, tache_id)
          SELECT f.id, f.agent_id, DATE '2026-10-12', 2,
                 (SELECT id FROM temps.categorie_activite WHERE est_projet = (a.matricule = 'A0009') ORDER BY code LIMIT 1),
                 CASE WHEN a.matricule = 'A0009' THEN p.id END,
                 CASE WHEN a.matricule = 'A0009' THEN (SELECT id FROM planif.tache WHERE projet_id = p.id) END
          FROM temps.feuille_temps f JOIN org.agent a ON a.id = f.agent_id
          CROSS JOIN (SELECT id FROM projet.projet WHERE code = 'PRJ-SRV-INF-RES') p;
        END $$;
        """;
}
