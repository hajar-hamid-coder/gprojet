using System.Net;
using System.Net.Http.Json;
using System.Text;
using ClosedXML.Excel;
using FluentAssertions;
using Gprojet.Backend.Contracts.Planification;
using Gprojet.Backend.Infrastructure.Authentification;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Npgsql;

namespace Gprojet.Backend.Tests.Integration;

/// <summary>
/// Imports Jira, Redmine, Trello, CSV et Excel sur pg-test (P16-T06) : export Jira d'exemple (tâches et tickets, bons statuts), simulation sans aucune écriture
/// (lignes comptées avant / après), correspondance des statuts, rattachement des tickets, sécurité du fichier (injection, formules, profondeur, périmètre).
/// </summary>
[Collection(PgTestGroupe.Nom)]
[Trait("Category", "Integration")]
public sealed class ImportsApiTests(PgTestFixture pg)
{
    private sealed record Contexte(string S, Guid Projet, Guid Phase, Guid PhaseAutre, Guid Chef, Guid Hors);

    private const string JiraJson = """
        {"issues":[
          {"key":"PRJ-1","fields":{"summary":"Module authentification","issuetype":{"name":"Epic"},"status":{"name":"In Progress"},"priority":{"name":"High"},"timeoriginalestimate":28800,"duedate":"2032-06-30"}},
          {"key":"PRJ-2","fields":{"summary":"Écran de connexion","issuetype":{"name":"Story"},"status":{"name":"Done"},"priority":{"name":"Medium"},
             "description":{"type":"doc","content":[{"type":"paragraph","content":[{"type":"text","text":"Formulaire login"}]}]}}},
          {"key":"PRJ-3","fields":{"summary":"Erreur 500 au login","issuetype":{"name":"Bug"},"status":{"name":"Closed"},"priority":{"name":"Highest"},"parent":{"key":"PRJ-1"}}},
          {"key":"PRJ-4","fields":{"summary":"Valider le mot de passe","issuetype":{"name":"Sub-task"},"status":{"name":"To Do"},"parent":{"key":"PRJ-2"},"timeoriginalestimate":7200}},
          {"key":"PRJ-5","fields":{"summary":"Fuite mémoire","issuetype":{"name":"Bug"},"status":{"name":"Statut inconnu"},"priority":{"name":"Low"}}},
          {"key":"PRJ-6","fields":{"summary":"=HYPERLINK(\"http://x\")","issuetype":{"name":"Task"},"status":{"name":"In Review"}}},
          {"key":"PRJ-7","fields":{"summary":"","issuetype":{"name":"Task"}}}
        ]}
        """;

    [Fact]
    public async Task Export_Jira_cree_taches_et_tickets_avec_les_bons_statuts_et_la_simulation_n_ecrit_rien()
    {
        var x = await SemerAsync();
        await using var f = Fabrique();
        var chef = Client(f, "dir" + x.S);
        var url = $"/api/projets/{x.Projet}/imports";
        var dto = Dto(FormatImport.Jira, JiraJson, x.Phase);
        var avant = await EtatAsync(x);

        // Simulation : le rapport complet, mais aucune ligne écrite (tâches, tickets, numérotation, historique).
        var simule = await Lire<RapportImportDto>(await chef.PostAsJsonAsync(url + "/simulation", dto));
        simule.Should().Match<RapportImportDto>(r => r.Simulation && r.Lues == 7 && r.TachesCreees == 4 && r.TicketsCrees == 3 && r.Rejetees == 1);
        simule.Elements.Single(e => e.Erreur != null).Erreur.Should().Contain("Titre");
        simule.Statuts.Should().Contain(s => s.Source == "Done" && s.Cible == "Terminée" && s.Nature == "TACHE")
            .And.Contain(s => s.Source == "Closed" && s.Cible == "Terminé" && s.Nature == "TICKET")
            .And.Contain(s => s.Source == "Statut inconnu" && s.Origine == "DEFAUT");
        simule.Avertissements.Should().Contain(a => a.Contains("tâche d'accueil"));
        (await EtatAsync(x)).Should().Be(avant);

        // Import réel : mêmes compteurs, statuts posés dans les workflows, tickets sous leur tâche, numéros attribués.
        var reel = await Lire<RapportImportDto>(await chef.PostAsJsonAsync(url, dto));
        reel.Should().Match<RapportImportDto>(r => !r.Simulation && r.TachesCreees == 4 && r.TicketsCrees == 3);
        (await StatutTacheAsync(x, "Module authentification")).Should().Be("EN_COURS");
        (await StatutTacheAsync(x, "Écran de connexion")).Should().Be("TERMINEE");
        (await StatutTacheAsync(x, "'=HYPERLINK(\"http://x\")")).Should().Be("EN_COURS", "« In Review » est une revue : catégorie en cours");
        (await StatutTicketAsync(x, "Erreur 500 au login")).Should().Be("TERMINE");
        (await StatutTicketAsync(x, "Valider le mot de passe")).Should().Be("OUVERT");
        (await StatutTicketAsync(x, "Fuite mémoire")).Should().Be("OUVERT");
        (await Scalaire($"SELECT t.titre FROM planif.ticket k JOIN planif.tache t ON t.id = k.tache_id WHERE k.projet_id = '{x.Projet}' AND k.titre = 'Erreur 500 au login'")).Should().Be("Module authentification");
        (await Scalaire($"SELECT t.titre FROM planif.ticket k JOIN planif.tache t ON t.id = k.tache_id WHERE k.projet_id = '{x.Projet}' AND k.titre = 'Valider le mot de passe'")).Should().Be("Écran de connexion");
        (await Scalaire($"SELECT t.titre FROM planif.ticket k JOIN planif.tache t ON t.id = k.tache_id WHERE k.projet_id = '{x.Projet}' AND k.titre = 'Fuite mémoire'")).Should().Be("Tickets importés (Jira)");
        (await Scalaire($"SELECT priorite FROM planif.ticket WHERE projet_id = '{x.Projet}' AND titre = 'Erreur 500 au login'")).Should().Be("CRITIQUE");
        (await Scalaire($"SELECT charge_estimee_h::text FROM planif.tache WHERE projet_id = '{x.Projet}' AND titre = 'Module authentification'")).Should().StartWith("8");
        (await Scalaire($"SELECT estimation_h::text FROM planif.ticket WHERE projet_id = '{x.Projet}' AND titre = 'Valider le mot de passe'")).Should().StartWith("2");
        (await Scalaire($"SELECT description FROM planif.tache WHERE projet_id = '{x.Projet}' AND titre = 'Écran de connexion'")).Should().Be("Formulaire login");
        (await Scalaire($"SELECT string_agg(numero, ',' ORDER BY numero) FROM planif.ticket WHERE projet_id = '{x.Projet}'")).Should().Be($"AU-{x.S}-T1,AU-{x.S}-T2,AU-{x.S}-T3");
        (await Scalaire($"SELECT count(DISTINCT phase_id)::text FROM planif.tache WHERE projet_id = '{x.Projet}'")).Should().Be("1");
        (await Scalaire($"SELECT avancement_pct::text FROM planif.tache WHERE projet_id = '{x.Projet}' AND titre = 'Écran de connexion'")).Should().StartWith("100");
    }

    [Fact]
    public async Task Export_Jira_CSV_estimation_en_secondes_description_multiligne_et_statuts_explicites()
    {
        var x = await SemerAsync();
        await using var f = Fabrique();
        var chef = Client(f, "dir" + x.S);
        var csv = "Summary,Issue key,Issue Type,Status,Priority,Parent,Original Estimate,Due Date,Description\r\n"
            + "\"Lot, A\",PRJ-1,Epic,\"To Do\",High,,14400,27/Dec/32 10:00 AM,\"Ligne 1\r\nLigne \"\"2\"\"\"\r\n"
            + "Bug réseau,PRJ-2,Bug,\"En attente client\",Medium,PRJ-1,,,\r\n";
        var dto = Dto(FormatImport.Jira, csv, x.Phase) with { Statuts = new Dictionary<string, string> { ["En attente client"] = "EN_REVUE", ["Inutile"] = "TERMINE" } };

        var rapport = await Lire<RapportImportDto>(await chef.PostAsJsonAsync($"/api/projets/{x.Projet}/imports", dto));
        rapport.Should().Match<RapportImportDto>(r => r.TachesCreees == 1 && r.TicketsCrees == 1 && r.Rejetees == 0);
        rapport.Statuts.Should().Contain(s => s.Source == "En attente client" && s.Cible == "En revue" && s.Origine == "EXPLICITE");
        (await StatutTicketAsync(x, "Bug réseau")).Should().Be("EN_REVUE");
        (await Scalaire($"SELECT charge_estimee_h::text || '|' || date_fin_prevue::text || '|' || description FROM planif.tache WHERE projet_id = '{x.Projet}' AND titre = 'Lot, A'"))
            .Should().StartWith("4").And.Contain("|2032-12-27|").And.EndWith("Ligne 1\r\nLigne \"2\"");
        (await Scalaire($"SELECT t.titre FROM planif.ticket k JOIN planif.tache t ON t.id = k.tache_id WHERE k.projet_id = '{x.Projet}'")).Should().Be("Lot, A");
    }

    [Fact]
    public async Task Redmine_CSV_point_virgule_et_Trello_JSON_cartes_et_checklists()
    {
        var x = await SemerAsync();
        await using var f = Fabrique();
        var chef = Client(f, "dir" + x.S);
        var url = $"/api/projets/{x.Projet}/imports";
        var redmine = "#;Projet;Tracker;Statut;Priorité;Sujet;Tâche parente;Temps estimé\n"
            + "12;P;Fonctionnalité;Nouveau;Normal;Page d'accueil;;3,5\n"
            + "13;P;Anomalie;Résolu;Urgent;Logo cassé;12;1\n"
            + "14;P;Anomalie;Fermé;Faible;Faute de frappe;12;\n";
        var r1 = await Lire<RapportImportDto>(await chef.PostAsJsonAsync(url, Dto(FormatImport.Redmine, redmine, x.Phase)));
        r1.Should().Match<RapportImportDto>(r => r.TachesCreees == 1 && r.TicketsCrees == 2);
        (await StatutTacheAsync(x, "Page d'accueil")).Should().Be("A_FAIRE");
        (await StatutTicketAsync(x, "Logo cassé")).Should().Be("TERMINE");
        (await Scalaire($"SELECT charge_estimee_h::text FROM planif.tache WHERE projet_id = '{x.Projet}' AND titre = 'Page d''accueil'")).Should().StartWith("3.5");

        const string trello = """
            {"lists":[{"id":"l1","name":"À faire"},{"id":"l2","name":"En cours"},{"id":"l3","name":"Terminé"}],
             "cards":[{"id":"c1","name":"Carte A","desc":"d","idList":"l2","closed":false,"due":"2032-07-01T12:00:00.000Z"},
                      {"id":"c2","name":"Carte B","idList":"l3","closed":false},
                      {"id":"c3","name":"Archivée","idList":"l1","closed":true}],
             "checklists":[{"idCard":"c1","checkItems":[{"id":"i1","name":"Item fait","state":"complete"},{"id":"i2","name":"Item à faire","state":"incomplete"}]},
                           {"idCard":"c3","checkItems":[{"id":"i3","name":"Item d'archive","state":"complete"}]}]}
            """;
        var r2 = await Lire<RapportImportDto>(await chef.PostAsJsonAsync(url, Dto(FormatImport.Trello, trello, x.Phase)));
        r2.Should().Match<RapportImportDto>(r => r.TachesCreees == 2 && r.TicketsCrees == 2 && r.Rejetees == 0);
        r2.Avertissements.Should().Contain(a => a.Contains("archivée"));
        (await StatutTacheAsync(x, "Carte A")).Should().Be("EN_COURS");
        (await StatutTacheAsync(x, "Carte B")).Should().Be("TERMINEE");
        (await StatutTicketAsync(x, "Item fait")).Should().Be("TERMINE");
        (await StatutTicketAsync(x, "Item à faire")).Should().Be("OUVERT");
        (await Scalaire($"SELECT t.titre FROM planif.ticket k JOIN planif.tache t ON t.id = k.tache_id WHERE k.projet_id = '{x.Projet}' AND k.titre = 'Item fait'")).Should().Be("Carte A");
        (await CompterAsync($"SELECT count(*) FROM planif.ticket WHERE projet_id = '{x.Projet}' AND titre = 'Item d''archive'")).Should().Be(0);
    }

    [Fact]
    public async Task Csv_generique_et_Excel_avec_correspondance_de_colonnes_les_formules_ne_sont_pas_executees()
    {
        var x = await SemerAsync();
        await using var f = Fabrique();
        var chef = Client(f, "dir" + x.S);
        var url = $"/api/projets/{x.Projet}/imports";
        var colonnes = new Dictionary<string, string> { ["titre"] = "Libellé", ["statut"] = "Avancement", ["type"] = "Nature", ["parent"] = "Rattaché à", ["cle"] = "Réf" };

        var csv = "Réf;Libellé;Avancement;Nature;Rattaché à\nA1;Préparer le dossier;Fini;Chantier;\nA2;Relire;en cours;Question;A1\n+SUM(A1);Titre piégé;;;\n";
        var r1 = await Lire<RapportImportDto>(await chef.PostAsJsonAsync(url, Dto(FormatImport.Csv, csv, x.Phase) with { Colonnes = colonnes }));
        r1.Should().Match<RapportImportDto>(r => r.TachesCreees == 2 && r.TicketsCrees == 1);
        (await StatutTacheAsync(x, "Préparer le dossier")).Should().Be("TERMINEE");
        (await StatutTicketAsync(x, "Relire")).Should().Be("EN_COURS");

        using var classeur = new XLWorkbook();
        var feuille = classeur.AddWorksheet("Import");
        feuille.Cell(1, 1).Value = "Libellé";
        feuille.Cell(1, 2).Value = "Avancement";
        feuille.Cell(2, 1).Value = "Tâche Excel";
        feuille.Cell(2, 2).Value = "Terminé";
        feuille.Cell(3, 1).FormulaA1 = "=1+1";
        feuille.Cell(3, 2).Value = "En cours";
        feuille.Cell(4, 1).Value = "@SOMME(1)";
        using var ms = new MemoryStream();
        classeur.SaveAs(ms);
        var r2 = await Lire<RapportImportDto>(await chef.PostAsJsonAsync(url, new ImporterProjetDto(FormatImport.Excel, "plan.xlsx", Convert.ToBase64String(ms.ToArray()), x.Phase,
            new Dictionary<string, string> { ["titre"] = "Libellé", ["statut"] = "Avancement" })));
        r2.Should().Match<RapportImportDto>(r => r.TachesCreees == 2 && r.Rejetees == 1);
        r2.Avertissements.Should().Contain(a => a.Contains("formule"));
        (await StatutTacheAsync(x, "Tâche Excel")).Should().Be("TERMINEE");
        (await CompterAsync($"SELECT count(*) FROM planif.tache WHERE projet_id = '{x.Projet}' AND titre = '''@SOMME(1)'")).Should().Be(1, "le texte commençant par @ est neutralisé");
    }

    [Fact]
    public async Task Fichiers_invalides_ou_hors_perimetre_sont_refuses_sans_rien_ecrire()
    {
        var x = await SemerAsync();
        await using var f = Fabrique();
        var chef = Client(f, "dir" + x.S);
        var hors = Client(f, "hors" + x.S);
        var url = $"/api/projets/{x.Projet}/imports";
        var avant = await EtatAsync(x);

        // Périmètre : projet invisible 404, phase d'un autre projet 404 (jamais de création hors du projet cible).
        (await hors.PostAsJsonAsync(url, Dto(FormatImport.Jira, JiraJson, x.Phase))).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await hors.PostAsJsonAsync(url + "/simulation", Dto(FormatImport.Jira, JiraJson, x.Phase))).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await chef.PostAsJsonAsync(url, Dto(FormatImport.Jira, JiraJson, x.PhaseAutre))).StatusCode.Should().Be(HttpStatusCode.NotFound);

        // Contenu : JSON trop profond, JSON invalide, base 64 invalide, Excel qui n'en est pas un, statut cible inconnu, colonne introuvable, trop gros.
        var profond = new StringBuilder("{\"issues\":").Insert(0, "").Append(string.Concat(Enumerable.Repeat("[", 60))).Append(string.Concat(Enumerable.Repeat("]", 60))).Append('}').ToString();
        foreach (var (dto, attendu) in new[]
        {
            (Dto(FormatImport.Jira, profond, x.Phase), "JSON"),
            (Dto(FormatImport.Trello, "{pas du json", x.Phase), "JSON"),
            (Dto(FormatImport.Trello, "{\"lists\":[]}", x.Phase), "cards"),
            (Dto(FormatImport.Excel, "ce n'est pas un classeur", x.Phase), "illisible"),
            (Dto(FormatImport.Csv, "Titre\nA\n", x.Phase) with { Statuts = new Dictionary<string, string> { ["x"] = "N_IMPORTE_QUOI" } }, "inconnu"),
            (Dto(FormatImport.Csv, "Titre\nA\n", x.Phase) with { Colonnes = new Dictionary<string, string> { ["titre"] = "Absente" } }, "introuvable"),
            (Dto(FormatImport.Csv, "Autre\nA\n", x.Phase), "titre"),
            (Dto(FormatImport.Csv, "Titre\n" + string.Concat(Enumerable.Repeat("a\n", 1100)), x.Phase), "dépasse"),
        })
        {
            var r = await chef.PostAsJsonAsync(url, dto);
            r.StatusCode.Should().Be(HttpStatusCode.BadRequest, attendu);
            (await r.Content.ReadAsStringAsync()).Should().Contain(attendu);
        }

        (await chef.PostAsJsonAsync(url, Dto(FormatImport.Csv, "x", x.Phase) with { ContenuBase64 = "pas du base64 !!" })).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var gros = Convert.ToBase64String(new byte[Contracts.Planification.LimitesImport.OctetsMax + 1]);
        (await chef.PostAsJsonAsync(url, Dto(FormatImport.Csv, "x", x.Phase) with { ContenuBase64 = gros })).StatusCode.Should().Be(HttpStatusCode.BadRequest);

        (await EtatAsync(x)).Should().Be(avant);

        // Rejets par ligne : clé en double et titre manquant n'empêchent pas le reste.
        var rapport = await Lire<RapportImportDto>(await chef.PostAsJsonAsync(url + "/simulation", Dto(FormatImport.Csv, "Clé,Titre\nA,Un\nA,Deux\nB,\nC,Trois\n", x.Phase)));
        rapport.Should().Match<RapportImportDto>(r => r.Lues == 4 && r.TachesCreees == 2 && r.Rejetees == 2);
        rapport.Elements.Where(e => e.Erreur != null).Select(e => e.Ligne).Should().Equal(3, 4);
    }

    // ---------- outils ----------

    private static ImporterProjetDto Dto(FormatImport format, string contenu, Guid phase) =>
        new(format, "export." + (format == FormatImport.Excel ? "xlsx" : "txt"), Convert.ToBase64String(Encoding.UTF8.GetBytes(contenu)), phase);

    /// <summary>Photo des écritures possibles d'un import : tâches, tickets, numérotation, phases, historique du projet.</summary>
    private Task<string> EtatAsync(Contexte x) => Scalaire($"""
        SELECT (SELECT count(*) FROM planif.tache WHERE projet_id = '{x.Projet}')::text || '|'
            || (SELECT count(*) FROM planif.ticket WHERE projet_id = '{x.Projet}')::text || '|'
            || (SELECT prochain_numero_ticket FROM projet.projet WHERE id = '{x.Projet}')::text || '|'
            || (SELECT count(*) FROM planif.phase WHERE projet_id = '{x.Projet}')::text || '|'
            || (SELECT count(*) FROM commun.historique WHERE agent_id = '{x.Chef}')::text
        """);

    private Task<string> StatutTacheAsync(Contexte x, string titre) =>
        Scalaire($"SELECT s.code FROM planif.tache t JOIN planif.statut_workflow s ON s.id = t.statut_id WHERE t.projet_id = '{x.Projet}' AND t.titre = '{titre.Replace("'", "''")}'");

    private Task<string> StatutTicketAsync(Contexte x, string titre) =>
        Scalaire($"SELECT s.code FROM planif.ticket t JOIN planif.statut_workflow s ON s.id = t.statut_id WHERE t.projet_id = '{x.Projet}' AND t.titre = '{titre.Replace("'", "''")}'");

    private async Task<Contexte> SemerAsync()
    {
        var s = Guid.NewGuid().ToString("N")[..8];
        Guid N() => Guid.CreateVersion7();
        var (d1, d2, dir, hors, type, projet, autre, phase, phaseAutre) = (N(), N(), N(), N(), N(), N(), N(), N(), N());
        await Executer($"""
            INSERT INTO org.entite_organisationnelle (id, code, libelle, niveau, chemin) VALUES ('{d1}', 'U1{s}', 'D1', 'DIRECTION', '{d1:N}');
            INSERT INTO org.entite_organisationnelle (id, code, libelle, niveau, chemin) VALUES ('{d2}', 'U2{s}', 'D2', 'DIRECTION', '{d2:N}');
            INSERT INTO org.agent (id, matricule, nom, prenom, email, entite_id) VALUES
              ('{dir}', 'dir{s}', 'Dir', 'P', 'dir{s}@x.ma', '{d1}'),
              ('{hors}', 'hors{s}', 'Hors', 'P', 'hors{s}@x.ma', '{d2}');
            UPDATE org.entite_organisationnelle SET responsable_id = '{dir}' WHERE id = '{d1}';
            UPDATE org.entite_organisationnelle SET responsable_id = '{hors}' WHERE id = '{d2}';
            INSERT INTO projet.type_projet (id, code, libelle) VALUES ('{type}', 'T{s}', 'T');
            INSERT INTO projet.projet (id, code, intitule, type_projet_id, createur_id, entite_creatrice_id, chemin_entite, chef_projet_id)
              VALUES ('{projet}', 'AU-{s}', 'Projet importé', '{type}', '{dir}', '{d1}', '{d1:N}', '{dir}'),
                     ('{autre}', 'AA-{s}', 'Autre projet', '{type}', '{hors}', '{d2}', '{d2:N}', '{hors}');
            INSERT INTO projet.membre_projet (projet_id, agent_id, role_projet) VALUES ('{projet}', '{dir}', 'CHEF_PROJET'), ('{autre}', '{hors}', 'CHEF_PROJET');
            INSERT INTO planif.phase (id, projet_id, nom, ordre) VALUES ('{phase}', '{projet}', 'Réalisation', 1), ('{phaseAutre}', '{autre}', 'Phase', 1);
            """);
        return new(s, projet, phase, phaseAutre, dir, hors);
    }

    private async Task Executer(string sql)
    {
        await using var c = pg.Ouvrir();
        await c.OpenAsync();
        await new NpgsqlCommand(sql, c).ExecuteNonQueryAsync();
    }

    private async Task<string> Scalaire(string sql)
    {
        await using var c = pg.Ouvrir();
        await c.OpenAsync();
        return (string)(await new NpgsqlCommand(sql, c).ExecuteScalarAsync())!;
    }

    private async Task<long> CompterAsync(string sql)
    {
        await using var c = pg.Ouvrir();
        await c.OpenAsync();
        return (long)(await new NpgsqlCommand(sql, c).ExecuteScalarAsync())!;
    }

    private WebApplicationFactory<Program> Fabrique() =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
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

    private static async Task<T> Lire<T>(HttpResponseMessage r)
    {
        r.StatusCode.Should().Be(HttpStatusCode.OK, await r.Content.ReadAsStringAsync());
        return (await r.Content.ReadFromJsonAsync<T>())!;
    }
}
