using System.Data.Common;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using FluentAssertions;
using Gprojet.Backend.Contracts.Exigences;
using Gprojet.Backend.Infrastructure.Authentification;
using Gprojet.Backend.Repositories;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Gprojet.Backend.Tests.Integration;

/// <summary>
/// Matrice de traçabilité sur pg-test (P14-T06). Jeu de données avec exactement 3 trous connus (EXG-002 sans écran, EXG-003 sans ticket, ECR-003 sans
/// exigence), le reste complet ; version obsolète ignorée, exigence rejetée exclue, lien vers un ticket d'un autre projet jamais exposé, merge request
/// déduite des commentaires GitLab, 404 hors périmètre, observateur en lecture, export CSV neutralisé, nombre de requêtes SQL fixe.
/// </summary>
[Collection(PgTestGroupe.Nom)]
[Trait("Category", "Integration")]
public sealed class TracabiliteApiTests(PgTestFixture pg)
{
    private const string TitreHostile = "=cmd|' /C calc'!A0";

    private sealed record Monde(string Sfx, Guid Projet, Guid Autre, Guid Exg2, Guid Exg3, Guid Exg4Ancienne, Guid Ecr3, Guid TicketAutre);

    /// <summary>Compte les commandes SQL envoyées (toutes requêtes confondues).</summary>
    private sealed class CompteurCommandes : DbCommandInterceptor
    {
        private int _nombre;

        public int Nombre => _nombre;

        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
        {
            Interlocked.Increment(ref _nombre);
            return base.ReaderExecutingAsync(command, eventData, result, cancellationToken);
        }

        public override ValueTask<InterceptionResult<object>> ScalarExecutingAsync(DbCommand command, CommandEventData eventData, InterceptionResult<object> result, CancellationToken cancellationToken = default)
        {
            Interlocked.Increment(ref _nombre);
            return base.ScalarExecutingAsync(command, eventData, result, cancellationToken);
        }
    }

    private async Task Executer(string sql)
    {
        await using var c = pg.Ouvrir();
        await c.OpenAsync();
        await new NpgsqlCommand(sql, c).ExecuteNonQueryAsync();
    }

    private async Task<Monde> SemerAsync()
    {
        var s = Guid.NewGuid().ToString("N")[..8];
        Guid N() => Guid.CreateVersion7();
        var (d1, d2, dir, hors, obs, type, projet, autre) = (N(), N(), N(), N(), N(), N(), N(), N());
        var (modele, module, ent1, ent2) = (N(), N(), N(), N());
        var (ecr1, ecr2, ecr3) = (N(), N(), N());
        var (phase, tache, phaseB, tacheB, t1, t2, tx) = (N(), N(), N(), N(), N(), N(), N());
        var (rg1, x1, x2, x3, x4a, x4, x5, x6) = (N(), N(), N(), N(), N(), N(), N(), N());
        const string StatutTache = "(SELECT s.id FROM planif.statut_workflow s JOIN planif.workflow w ON w.id = s.workflow_id WHERE w.type_element = 'TACHE' AND s.est_initial LIMIT 1)";
        const string StatutTicket = "(SELECT s.id FROM planif.statut_workflow s JOIN planif.workflow w ON w.id = s.workflow_id WHERE w.type_element = 'TICKET' AND s.est_initial LIMIT 1)";
        string Ticket(Guid id, Guid t, Guid p, string numero) =>
            $"INSERT INTO planif.ticket (id, tache_id, projet_id, numero, type_ticket_id, statut_id, titre, rapporteur_id) VALUES ('{id}', '{t}', '{p}', '{numero}', (SELECT id FROM planif.type_ticket LIMIT 1), {StatutTicket}, 'Ticket {numero}', '{dir}');\n";
        string Exigence(Guid id, int numero, string statut, string titre, string typeExg = "FONCTIONNELLE", int version = 1, bool courante = true) =>
            $"INSERT INTO exigences.exigence (id, projet_id, numero, type_exigence, titre, statut, version, est_courante) VALUES ('{id}', '{projet}', {numero}, '{typeExg}', '{titre.Replace("'", "''")}', '{statut}', {version}, {courante});\n";
        string Lien(Guid exigence, string colonne, Guid cible) =>
            $"INSERT INTO exigences.lien_tracabilite (exigence_id, {colonne}) VALUES ('{exigence}', '{cible}');\n";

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
              VALUES ('{projet}', 'PT-{s}', 'Projet traçabilité', '{type}', '{dir}', '{d1}', '{d1:N}'),
                     ('{autre}', 'PA-{s}', 'Autre projet', '{type}', '{dir}', '{d1}', '{d1:N}');
            INSERT INTO projet.membre_projet (projet_id, agent_id, role_projet) VALUES ('{projet}', '{obs}', 'OBSERVATEUR');
            INSERT INTO modelisation.modele_domaine (id, projet_id, nom, namespace_racine) VALUES ('{modele}', '{projet}', 'Modèle', 'Acme');
            INSERT INTO modelisation.module (id, modele_id, code, nom, schema_bd, namespace) VALUES ('{module}', '{modele}', 'DOS', 'Dossiers', 'dos', 'Acme.Dos');
            INSERT INTO modelisation.entite (id, module_id, nom, nom_technique, nom_pluriel) VALUES
              ('{ent1}', '{module}', 'Dossier', 'dossier', 'dossiers'), ('{ent2}', '{module}', 'Usager', 'usager', 'usagers');
            INSERT INTO conception.ecran (id, projet_id, numero, nom, entite_id) VALUES
              ('{ecr1}', '{projet}', 1, 'Liste des dossiers', '{ent1}'), ('{ecr2}', '{projet}', 2, 'Fiche usager', '{ent2}'), ('{ecr3}', '{projet}', 3, 'Écran orphelin', NULL);
            INSERT INTO planif.phase (id, projet_id, nom, ordre) VALUES ('{phase}', '{projet}', 'Phase', 1), ('{phaseB}', '{autre}', 'Phase', 1);
            INSERT INTO planif.tache (id, phase_id, projet_id, code_wbs, titre, ordre, statut_id)
              VALUES ('{tache}', '{phase}', '{projet}', '1', 'Tâche', 1, {StatutTache}), ('{tacheB}', '{phaseB}', '{autre}', '1', 'Tâche', 1, {StatutTache});
            INSERT INTO exigences.regle_gestion (id, projet_id, numero, titre, description) VALUES ('{rg1}', '{projet}', 1, 'Règle', 'Description');
            """;
        sql += Ticket(t1, tache, projet, $"T1-{s}") + Ticket(t2, tache, projet, $"T2-{s}") + Ticket(tx, tacheB, autre, $"TX-{s}");
        sql += Exigence(x1, 1, "VALIDEE", TitreHostile) + Lien(x1, "ecran_id", ecr1) + Lien(x1, "entite_id", ent1) + Lien(x1, "ticket_id", t1) + Lien(x1, "regle_gestion_id", rg1);
        // Trou 1 : EXG-002 sans écran.
        sql += Exigence(x2, 2, "VALIDEE", "Sans écran") + Lien(x2, "entite_id", ent2) + Lien(x2, "ticket_id", t2);
        // Trou 2 : EXG-003 sans ticket de SON projet (le lien vers un ticket d'un autre projet ne compte pas et n'est jamais exposé).
        sql += Exigence(x3, 3, "A_VALIDER", "Sans ticket") + Lien(x3, "ecran_id", ecr2) + Lien(x3, "entite_id", ent2) + Lien(x3, "ticket_id", tx);
        // Version obsolète sans lien : ignorée ; la version courante est complète.
        sql += Exigence(x4a, 4, "VALIDEE", "Ancienne version", version: 1, courante: false);
        sql += Exigence(x4, 4, "VALIDEE", "Version courante", version: 2) + Lien(x4, "ecran_id", ecr1) + Lien(x4, "entite_id", ent1) + Lien(x4, "ticket_id", t1);
        // Rejetée sans lien : exclue de la détection.
        sql += Exigence(x5, 5, "REJETEE", "Rejetée");
        // Non fonctionnelle : seul le ticket est exigé.
        sql += Exigence(x6, 6, "VALIDEE", "Performance", "NON_FONCTIONNELLE") + Lien(x6, "ticket_id", t2);
        // Trou 3 : ECR-003 sans exigence (aucun lien).
        sql += $"""
            INSERT INTO commun.commentaire (type_cible, cible_id, auteur_id, contenu) VALUES
              ('TICKET', '{t1}', '{dir}', E'Merge request !12 : livraison\nhttps://gitlab/x\n[gitlab:grp/app!12]'),
              ('TICKET', '{t1}', '{dir}', E'Commit 0123abc : wip\nhttps://gitlab/c\n[gitlab:0123abcdef]'),
              ('TICKET', '{tx}', '{dir}', E'Merge request !99 : fuite\nhttps://gitlab/y\n[gitlab:grp/autre!99]');
            """;
        await Executer(sql);
        return new Monde(s, projet, autre, x2, x3, x4a, ecr3, tx);
    }

    private WebApplicationFactory<Program> Fabrique(CompteurCommandes? compteur = null) => new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
    {
        b.UseEnvironment("Development");
        b.UseSetting("ConnectionStrings:Gp", pg.Chaine);
        if (compteur is not null)
        {
            b.ConfigureServices(s => s.ConfigureDbContext<GpDbContext>(o => o.AddInterceptors(compteur)));
        }
    });

    private static HttpClient Client(WebApplicationFactory<Program> f, string matricule)
    {
        var c = f.CreateClient();
        c.DefaultRequestHeaders.Add(DevAuthHandler.EnTete, matricule);
        return c;
    }

    private static string Url(Guid projet, string suite = "") => $"/api/projets/{projet}/exigences/tracabilite{suite}";

    private static async Task<T> LireAsync<T>(HttpClient c, string url)
    {
        var r = await c.GetAsync(url);
        r.StatusCode.Should().Be(HttpStatusCode.OK, await r.Content.ReadAsStringAsync());
        return (await r.Content.ReadFromJsonAsync<T>())!;
    }

    [Fact]
    public async Task Trois_trous_connus_exactement_et_matrice_sans_fuite()
    {
        var m = await SemerAsync();
        await using var f = Fabrique();
        var chef = Client(f, "dir" + m.Sfx);

        // TEST DE VALIDATION : exactement ces 3 trous, ni plus ni moins.
        var trous = await LireAsync<TrousTracabiliteDto>(chef, Url(m.Projet, "/trous"));
        trous.Trous.Select(t => (t.Type, t.ObjetId, t.Code)).Should().Equal(
            (TypeDeTrouTracabilite.ExigenceSansEcran, m.Exg2, "EXG-002"),
            (TypeDeTrouTracabilite.ExigenceSansTicket, m.Exg3, "EXG-003"),
            (TypeDeTrouTracabilite.EcranSansExigence, m.Ecr3, "ECR-003"));
        trous.Total.Should().Be(3);
        trous.Totaux.Should().HaveCount(Enum.GetValues<TypeDeTrouTracabilite>().Length);
        trous.Totaux.Single(t => t.Type == TypeDeTrouTracabilite.ExigenceSansTest).Should().Be(new TotalTrousDto(TypeDeTrouTracabilite.ExigenceSansTest, 0, false));
        trous.Totaux.Where(t => t.Nombre > 0).Select(t => t.Type).Should().Equal(
            TypeDeTrouTracabilite.ExigenceSansEcran, TypeDeTrouTracabilite.ExigenceSansTicket, TypeDeTrouTracabilite.EcranSansExigence);

        var matrice = await LireAsync<MatriceTracabiliteDto>(chef, Url(m.Projet));
        matrice.NombreTrous.Should().Be(3);
        matrice.Lignes.Select(l => l.Code).Should().Equal("EXG-001", "EXG-002", "EXG-003", "EXG-004", "EXG-005", "EXG-006");
        matrice.Lignes.Should().NotContain(l => l.ExigenceId == m.Exg4Ancienne, "les versions obsolètes ne figurent jamais");
        matrice.Lignes.Single(l => l.Numero == 4).Titre.Should().Be("Version courante");
        matrice.Lignes.Select(l => l.Couverture).Should().Equal(
            StatutDeCouverture.Couverte, StatutDeCouverture.Incomplete, StatutDeCouverture.Incomplete,
            StatutDeCouverture.Couverte, StatutDeCouverture.NonConcernee, StatutDeCouverture.Couverte);

        var l1 = matrice.Lignes[0];
        l1.Ecrans.Select(e => e.Code).Should().Equal("ECR-001");
        l1.Entites.Select(e => e.Code).Should().Equal("dossier");
        l1.Tickets.Select(e => e.Code).Should().Equal($"T1-{m.Sfx}");
        l1.ReglesGestion.Select(e => e.Code).Should().Equal("RG-001");
        l1.MergeRequests.Should().ContainSingle().Which.Should().Be(new ElementTraceDto("grp/app!12", "Merge request !12 : livraison", null));

        // Le lien vers le ticket d'un autre projet n'apparaît nulle part (ni ticket ni merge request de ce ticket).
        var ligne3 = matrice.Lignes[2];
        ligne3.Tickets.Should().BeEmpty();
        ligne3.MergeRequests.Should().BeEmpty();
        var json = await chef.GetStringAsync(Url(m.Projet));
        json.Should().NotContain(m.TicketAutre.ToString()).And.NotContain($"TX-{m.Sfx}").And.NotContain("grp/autre!99");

        matrice.Colonnes.Select(c => (c.Colonne, c.Disponible, c.Concernees, c.Couvertes)).Should().Equal(
            (ColonneTracabilite.CasUtilisation, false, 0, 0),
            (ColonneTracabilite.Ecran, true, 4, 3),
            (ColonneTracabilite.Entite, true, 4, 4),
            (ColonneTracabilite.Ticket, true, 5, 4),
            (ColonneTracabilite.Test, false, 0, 0),
            (ColonneTracabilite.MergeRequest, true, 5, 2),
            (ColonneTracabilite.RegleGestion, true, 5, 1));
    }

    [Fact]
    public async Task Perimetre_observateur_et_export_csv()
    {
        var m = await SemerAsync();
        await using var f = Fabrique();

        var hors = Client(f, "hors" + m.Sfx);
        foreach (var suite in new[] { "", "/trous", "/export?format=csv" })
        {
            (await hors.GetAsync(Url(m.Projet, suite))).StatusCode.Should().Be(HttpStatusCode.NotFound, "projet hors périmètre : {0}", suite);
        }

        var observateur = Client(f, "obs" + m.Sfx);
        (await LireAsync<TrousTracabiliteDto>(observateur, Url(m.Projet, "/trous"))).Total.Should().Be(3);
        (await observateur.GetAsync(Url(m.Autre))).StatusCode.Should().Be(HttpStatusCode.NotFound, "l'observateur ne voit que son projet");

        var r = await observateur.GetAsync(Url(m.Projet, "/export?format=csv"));
        r.StatusCode.Should().Be(HttpStatusCode.OK);
        r.Content.Headers.ContentType!.MediaType.Should().Be("text/csv");
        r.Content.Headers.ContentDisposition!.FileName.Should().Be($"tracabilite-PT-{m.Sfx}.csv");
        var octets = await r.Content.ReadAsByteArrayAsync();
        octets.Take(3).Should().Equal(0xEF, 0xBB, 0xBF);
        var lignes = Encoding.UTF8.GetString(octets, 3, octets.Length - 3).Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
        lignes[0].Should().StartWith("Exigence;Titre;Type;Statut;Couverture;Cas d'utilisation;Écrans");
        lignes.Should().HaveCount(7);
        lignes[1].Should().StartWith("EXG-001;'=cmd|' /C calc'!A0;Fonctionnelle;Validée;Couverte;non disponible;ECR-001;dossier;");
        lignes.Should().NotContain(l => l.Contains(";=", StringComparison.Ordinal), "aucune cellule ne commence par une formule");
        string.Join('\n', lignes).Should().NotContain($"TX-{m.Sfx}");

        (await observateur.GetAsync(Url(m.Projet, "/export?format=xlsx"))).StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Nombre_de_requetes_sql_independant_du_volume()
    {
        var m = await SemerAsync();
        var compteur = new CompteurCommandes();
        await using var f = Fabrique(compteur);
        var chef = Client(f, "dir" + m.Sfx);
        await LireAsync<MatriceTracabiliteDto>(chef, Url(m.Projet)); // préchauffage (caches éventuels)

        async Task<int> MesurerAsync()
        {
            var avant = compteur.Nombre;
            await LireAsync<MatriceTracabiliteDto>(chef, Url(m.Projet));
            return compteur.Nombre - avant;
        }

        var petit = await MesurerAsync();
        // Volume ×4 : 20 exigences de plus, chacune liée à un écran nouveau, une entité et un ticket.
        var sql = "";
        for (var i = 0; i < 20; i++)
        {
            var (x, e) = (Guid.CreateVersion7(), Guid.CreateVersion7());
            sql += $"INSERT INTO conception.ecran (id, projet_id, numero, nom) VALUES ('{e}', '{m.Projet}', {100 + i}, 'E{i}');\n"
                + $"INSERT INTO exigences.exigence (id, projet_id, numero, type_exigence, titre, statut) VALUES ('{x}', '{m.Projet}', {100 + i}, 'FONCTIONNELLE', 'X{i}', 'VALIDEE');\n"
                + $"INSERT INTO exigences.lien_tracabilite (exigence_id, ecran_id) VALUES ('{x}', '{e}');\n"
                + $"INSERT INTO exigences.lien_tracabilite (exigence_id, entite_id) SELECT '{x}', entite_id FROM conception.ecran WHERE projet_id = '{m.Projet}' AND numero = 1;\n"
                + $"INSERT INTO exigences.lien_tracabilite (exigence_id, ticket_id) SELECT '{x}', ticket_id FROM exigences.lien_tracabilite l JOIN exigences.exigence x ON x.id = l.exigence_id WHERE x.projet_id = '{m.Projet}' AND x.numero = 1 AND l.ticket_id IS NOT NULL;\n";
        }

        await Executer(sql);
        var grand = await MesurerAsync();
        (await LireAsync<MatriceTracabiliteDto>(chef, Url(m.Projet))).Lignes.Should().HaveCount(26);
        grand.Should().Be(petit, "projections groupées : pas de requête par exigence (N+1)");
        petit.Should().BeLessThanOrEqualTo(20, "authentification et périmètre compris (16 mesurées en P14-T06)");
    }
}
