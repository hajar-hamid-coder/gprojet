using System.Globalization;
using System.Text.RegularExpressions;
using FluentAssertions;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Gprojet.E2E.Tests;

/// <summary>
/// Parcours critiques de bout en bout, menés par l'interface (clics et saisies Playwright) sur les données de démonstration.
/// Chaque test crée ses propres projets (suffixe unique) : aucun ne dépend de l'ordre d'exécution ni d'un autre test.
/// L'API ne sert qu'à préparer l'amont d'une étape (projet déjà affecté, tâche et ticket que l'interface ne sait pas encore créer).
/// </summary>
[Trait("Category", "E2E")]
[Collection(HoteE2E.Collection)]
public sealed class ParcoursCritiquesTests(HoteE2E hote)
{
    private static readonly LocatorAssertionsToBeVisibleOptions Visible = new() { Timeout = 30000 };
    private static readonly (string Libelle, string Code)[] CheminTicket =
        [("En cours", "EN_COURS"), ("En revue", "EN_REVUE"), ("À tester", "A_TESTER"), ("Terminé", "TERMINE")];

    [Fact]
    public async Task Un_chef_cree_un_projet_par_le_formulaire()
    {
        var s = Preparation.Suffixe();
        var intitule = "Projet E2E création " + s;
        await using var ctx = await hote.ContexteConnecteAsync("A0008");
        var page = await OuvrirAsync(ctx, "/projets/nouveau");

        await Etape("identification", async () =>
        {
            await page.Locator("#np-intitule").FillAsync(intitule);
            await page.Locator("#np-type").SelectOptionAsync(new SelectOptionValue { Index = 1 });
            await page.GetByRole(AriaRole.Button, new() { Name = "Suivant" }).ClickAsync();
        });
        await Etape("cadrage", async () =>
        {
            await Expect(page.Locator("#np-description")).ToBeVisibleAsync(Visible);
            await page.Locator("#np-description").FillAsync("Parcours E2E " + s);
            await page.GetByRole(AriaRole.Button, new() { Name = "Suivant" }).ClickAsync();
        });
        await Etape("récapitulatif et création", async () =>
        {
            await Expect(page.Locator(".recap")).ToContainTextAsync(intitule, new() { Timeout = 30000 });
            await page.GetByRole(AriaRole.Button, new() { Name = "Créer le projet" }).ClickAsync();
            await page.WaitForURLAsync(new Regex(@"/projets/[0-9a-f-]{36}$"), new() { Timeout = 30000 });
        });
        await Etape("fiche du projet créé", async () =>
        {
            await Expect(page.GetByRole(AriaRole.Heading, new() { Level = 1, Name = intitule })).ToBeVisibleAsync(Visible);
            await Expect(page.Locator(".page-header .subtitle")).ToHaveTextAsync(new Regex(@"^\S+"));
        });
    }

    [Fact]
    public async Task L_affectation_en_cascade_est_visible_dans_le_perimetre_et_invisible_hors_perimetre()
    {
        var s = Preparation.Suffixe();
        var intitule = "Projet E2E cascade " + s;
        Guid id;
        string libDivision, libService;
        using (var directeur = new ApiDev(hote.Url, "A0001"))
        {
            id = await Preparation.CreerProjetAsync(directeur, intitule);
            libDivision = await Preparation.LibelleEntiteAsync(directeur, "DIV-APP");
            libService = await Preparation.LibelleEntiteAsync(directeur, "SRV-APP-WEB");
        }

        await using var ctxHors = await hote.ContexteConnecteAsync("A0014"); // service SRV-INF-RES, autre division
        await using var ctxAgent = await hote.ContexteConnecteAsync("A0009"); // agent de SRV-APP-WEB
        (await EstListeAsync(ctxHors, id)).Should().BeFalse("le projet vient d'être créé au niveau direction");
        (await EstListeAsync(ctxAgent, id)).Should().BeFalse("l'agent du service ne voit rien tant que le projet ne lui est pas rattaché");

        await Etape("le directeur affecte à la division (onglet Affectation de la fiche)", async () =>
        {
            await using var ctx = await hote.ContexteConnecteAsync("A0001");
            var page = await OuvrirAsync(ctx, $"/projets/{id}");
            await page.GetByRole(AriaRole.Tab, new() { Name = "Affectation" }).ClickAsync();
            await Affecter(page, id, libDivision);
            await Expect(page.Locator("#fp-panneau")).ToContainTextAsync(libDivision, new() { Timeout = 30000 });
        });
        await Etape("le chef de division accepte (file « à accepter »)", () => AccepterAsync("A0002", intitule));
        await Etape("le chef de division affecte au service (file « à affecter »)", async () =>
        {
            await using var ctx = await hote.ContexteConnecteAsync("A0002");
            var page = await OuvrirAsync(ctx, "/projets/a-affecter");
            await LigneProjet(page, intitule).Locator($"#aff-{id:N}-affecter").ClickAsync();
            await ValiderAffectation(page, libService);
            await Expect(LigneProjet(page, intitule)).ToHaveCountAsync(0, new() { Timeout = 30000 });
        });
        await Etape("le chef de service accepte : le projet passe En cours", async () =>
        {
            await AccepterAsync("A0008", intitule);
            await using var ctx = await hote.ContexteConnecteAsync("A0008");
            var page = await OuvrirAsync(ctx, $"/projets/{id}");
            await Expect(page.Locator(".page-header .status-badge")).ToHaveTextAsync("En cours", new() { Timeout = 30000 });
        });

        // Un agent ne voit que les projets dont il est membre : en cours dans son service, il ne le voit pas encore.
        (await EstListeAsync(ctxAgent, id)).Should().BeFalse("un agent non membre n'a pas le projet dans sa liste, même s'il est dans le service porteur");
        await Preparation.AjouterMembreAsync(hote.Url, id, "A0009");
        (await EstListeAsync(ctxAgent, id)).Should().BeTrue("l'agent membre du projet doit le voir dans sa liste");
        (await EstListeAsync(ctxHors, id)).Should().BeFalse("SÉCURITÉ : un agent d'une autre division ne doit jamais voir ce projet dans sa liste");

        // Accès direct : l'URL et l'API ne doivent rien révéler (404, jamais de contenu).
        var pageHors = await OuvrirAsync(ctxHors, $"/projets/{id}");
        await Expect(pageHors.GetByText("Impossible de charger ce projet.")).ToBeVisibleAsync(Visible);
        await Expect(pageHors.GetByText(intitule)).ToHaveCountAsync(0);
        using var apiHors = new ApiDev(hote.Url, "A0014");
        (await apiHors.StatutGetAsync($"/api/projets/{id}")).Should().Be(404, "SÉCURITÉ : projet hors périmètre = 404");
        using var apiAgent = new ApiDev(hote.Url, "A0009");
        (await apiAgent.StatutGetAsync($"/api/projets/{id}")).Should().Be(200);
        (await EstListeAsync(ctxHors, id)).Should().BeFalse("SÉCURITÉ : toujours invisible hors périmètre après l'ajout de l'agent à l'équipe");
    }

    [Fact]
    public async Task Le_chef_de_service_compose_l_equipe()
    {
        var s = Preparation.Suffixe();
        var id = await Preparation.ProjetEnCoursAsync(hote.Url, "Projet E2E équipe " + s);
        await using var ctx = await hote.ContexteConnecteAsync("A0008");
        var page = await OuvrirAsync(ctx, $"/projets/{id}");

        await Etape("ouvrir l'onglet Équipe", async () =>
        {
            await page.GetByRole(AriaRole.Tab, new() { Name = "Équipe" }).ClickAsync();
            await Expect(page.Locator("#eq-ajouter")).ToBeVisibleAsync(Visible);
        });
        foreach (var (matricule, prenom, nom) in new[] { ("A0009", "Rachid", "Sefrioui"), ("A0010", "Ghita", "Fassi") })
        {
            await Etape($"ajouter {matricule}", async () =>
            {
                await page.Locator("#eq-ajouter").ClickAsync();
                var dlg = page.GetByRole(AriaRole.Dialog);
                await dlg.Locator("#eq-agent").SelectOptionAsync(new SelectOptionValue { Label = $"{prenom} {nom} ({matricule})" });
                await dlg.GetByRole(AriaRole.Button, new() { Name = "Enregistrer" }).ClickAsync();
                await Expect(page.Locator("table.table-gp tbody th[scope=row]").Filter(new() { HasText = nom })).ToBeVisibleAsync(Visible);
            });
        }

        await Etape("désigner un chef de projet", async () =>
        {
            await page.GetByRole(AriaRole.Button, new() { NameRegex = new Regex("Désigner .*Sefrioui.* chef de projet") }).ClickAsync();
            await page.GetByRole(AriaRole.Dialog).GetByRole(AriaRole.Button, new() { Name = "Chef", Exact = false }).First.ClickAsync();
            await Expect(page.Locator("table.table-gp tbody tr").Filter(new() { HasText = "Sefrioui" })).ToContainTextAsync("Chef de projet", new() { Timeout = 30000 });
        });

        await Etape("retirer un membre", async () =>
        {
            await page.GetByRole(AriaRole.Button, new() { NameRegex = new Regex("Retirer .*Fassi.* de l'équipe") }).ClickAsync();
            await page.GetByRole(AriaRole.Dialog).GetByRole(AriaRole.Button, new() { Name = "Retirer" }).ClickAsync();
            await Expect(page.Locator("table.table-gp tbody th[scope=row]").Filter(new() { HasText = "Fassi" })).ToHaveCountAsync(0, new() { Timeout = 30000 });
        });
    }

    [Fact]
    public async Task Les_phases_du_modele_sont_visibles_et_le_ticket_avance_dans_le_kanban()
    {
        var s = Preparation.Suffixe();
        var id = await Preparation.ProjetEnCoursAsync(hote.Url, "Projet E2E planification " + s);
        var numero = await Preparation.TacheEtTicketAsync(hote, id, s, "A0009");
        await using var ctx = await hote.ContexteConnecteAsync("A0008");

        var page = await OuvrirAsync(ctx, $"/projets/{id}");
        await Etape("phases issues du modèle de type", async () =>
        {
            await page.GetByRole(AriaRole.Tab, new() { Name = "Phases" }).ClickAsync();
            await Expect(page.Locator("table.table-gp tbody tr").First).ToBeVisibleAsync(Visible);
        });

        await Etape("liste hiérarchique phase > tâche > ticket", async () =>
        {
            await page.GotoAsync($"/projets/{id}/planification");
            await Expect(page.GetByRole(AriaRole.Button, new() { Name = "Tâche E2E " + s, Exact = true })).ToBeVisibleAsync(Visible);
        });

        await Etape("ticket Ouvert vers Terminé dans le kanban", () => TerminerTicketAsync(page, numero));
    }

    [Fact]
    public async Task L_agent_saisit_un_temps_et_son_chef_le_valide()
    {
        var s = Preparation.Suffixe();
        var id = await Preparation.ProjetEnCoursAsync(hote.Url, "Projet E2E temps " + s);
        var numero = await Preparation.TacheEtTicketAsync(hote, id, s, "A0009");
        await Etape("l'agent saisit 3 h sur son ticket puis soumet la feuille", async () =>
        {
            await using var ctx = await hote.ContexteConnecteAsync("A0009");
            var page = await OuvrirAsync(ctx, "/temps");
            await page.GetByRole(AriaRole.Button, new() { Name = "Ajouter une saisie" }).ClickAsync();
            var dlg = page.GetByRole(AriaRole.Dialog);
            await dlg.Locator("#tp-duree").FillAsync("3");
            await dlg.Locator("#tp-categorie").SelectOptionAsync(new SelectOptionValue { Label = "Développement" });
            await Expect(dlg.Locator("#tp-cible")).ToBeVisibleAsync(Visible);
            await dlg.Locator("#tp-cible").SelectOptionAsync(new SelectOptionValue { Label = $"{numero} - Ticket E2E {s}" });
            await dlg.GetByRole(AriaRole.Button, new() { Name = "Enregistrer" }).ClickAsync();
            await Expect(page.Locator("table.grille-temps tfoot")).ToContainTextAsync("3 h", new() { Timeout = 30000 });
            await page.GetByRole(AriaRole.Button, new() { Name = "Soumettre la feuille" }).ClickAsync();
            await Expect(page.Locator(".card-header .status-badge")).ToHaveTextAsync("Soumise", new() { Timeout = 30000 });
        });

        await Etape("le chef voit la feuille en attente, l'examine et la valide", async () =>
        {
            await using var ctx = await hote.ContexteConnecteAsync("A0008");
            var page = await OuvrirAsync(ctx, "/temps/validation");
            await page.Locator("tr[data-agent*='Sefrioui']").GetByRole(AriaRole.Button, new() { Name = "Examiner" }).ClickAsync();
            await Expect(page.Locator("#tv-detail")).ToBeVisibleAsync(Visible);
            await page.GetByRole(AriaRole.Button, new() { Name = "Valider", Exact = true }).ClickAsync();
            await Expect(page.Locator("tr[data-agent*='Sefrioui']")).ToHaveCountAsync(0, new() { Timeout = 30000 });
        });

        await Etape("l'agent retrouve sa feuille Validée, en lecture seule", async () =>
        {
            await using var ctx = await hote.ContexteConnecteAsync("A0009");
            var page = await OuvrirAsync(ctx, "/temps");
            await Expect(page.Locator(".card-header .status-badge")).ToHaveTextAsync("Validée", new() { Timeout = 30000 });
            await Expect(page.GetByRole(AriaRole.Button, new() { Name = "Ajouter une saisie" })).ToHaveCountAsync(0);
        });
    }

    [Fact]
    public async Task Le_tableau_de_bord_directeur_reflete_le_projet_et_son_avancement()
    {
        var s = Preparation.Suffixe();
        var intitule = "Projet E2E tableau " + s;
        const string division = "Division des applications";
        await using var ctx = await hote.ContexteConnecteAsync("A0001");

        var avant = await LireTableauAsync(ctx, division);
        Guid id;
        using (var directeur = new ApiDev(hote.Url, "A0001"))
        {
            id = await Preparation.CreerProjetAsync(directeur, intitule);
            await directeur.PostAsync($"/api/projets/{id}/affectations", new { entiteCibleId = await Preparation.EntiteIdAsync(directeur, "DIV-APP") });
        }

        await Etape("le projet affecté mais pas encore accepté figure dans « non affectés »", async () =>
        {
            var page = await OuvrirAsync(ctx, "/portefeuille");
            await Expect(page.Locator("#rp-non-affectes")).ToContainTextAsync(intitule, new() { Timeout = 30000 });
            await page.CloseAsync();
        });

        await Preparation.AffecterEtAccepterAsync(hote.Url, id, "A0001", "A0002", "DIV-APP", dejaAffecte: true);
        await Preparation.AffecterEtAccepterAsync(hote.Url, id, "A0002", "A0008", "SRV-APP-WEB");
        var numero = await Preparation.TacheEtTicketAsync(hote, id, s, "A0009");
        var avantAvancement = await LireTableauAsync(ctx, division);
        avantAvancement.Projets.Should().Be(avant.Projets + 1, "le nouveau projet est compté dans la division");

        await Etape("le chef termine le ticket par l'interface", async () =>
        {
            await using var chef = await hote.ContexteConnecteAsync("A0008");
            var page = await OuvrirAsync(chef, $"/projets/{id}/planification");
            await TerminerTicketAsync(page, numero);
        });

        await Etape("le tableau de bord du directeur reflète l'avancement", async () =>
        {
            var apres = await LireTableauAsync(ctx, division);
            apres.Projets.Should().Be(avantAvancement.Projets);
            apres.AvancementPct.Should().BeGreaterThan(avantAvancement.AvancementPct, "un ticket terminé fait progresser l'avancement moyen de la division");
        });
    }

    // ----- aides -----

    private static async Task<IPage> OuvrirAsync(IBrowserContext ctx, string chemin)
    {
        var page = await ctx.NewPageAsync();
        page.SetDefaultTimeout(30000);
        await page.GotoAsync(chemin);
        await page.WaitForSelectorAsync(".chargement-initial", new() { State = WaitForSelectorState.Detached, Timeout = 60000 });
        return page;
    }

    private static ILocator LigneProjet(IPage page, string intitule) => page.Locator("tbody tr").Filter(new() { HasText = intitule });

    private async Task AccepterAsync(string matricule, string intitule)
    {
        await using var ctx = await hote.ContexteConnecteAsync(matricule);
        var page = await OuvrirAsync(ctx, "/projets/a-affecter");
        await LigneProjet(page, intitule).GetByRole(AriaRole.Button, new() { Name = "Accepter" }).ClickAsync();
        await page.GetByRole(AriaRole.Dialog).GetByRole(AriaRole.Button, new() { Name = "Accepter" }).ClickAsync();
        await Expect(page.Locator("section[aria-labelledby=aff-h-accepter]").GetByText(intitule)).ToHaveCountAsync(0, new() { Timeout = 30000 });
    }

    private static async Task Affecter(IPage page, Guid id, string libelleCible)
    {
        await page.Locator($"#aff-{id:N}-affecter").ClickAsync();
        await ValiderAffectation(page, libelleCible);
    }

    private static async Task ValiderAffectation(IPage page, string libelleCible)
    {
        var dlg = page.GetByRole(AriaRole.Dialog);
        await dlg.Locator("#aff-cible").SelectOptionAsync(new SelectOptionValue { Label = libelleCible });
        await dlg.GetByRole(AriaRole.Button, new() { Name = "Affecter", Exact = true }).ClickAsync();
        await Expect(dlg).ToHaveCountAsync(0, new() { Timeout = 30000 });
    }

    /// <summary>Depuis la page de planification : ouvre le kanban et fait passer l'unique ticket de Ouvert à Terminé, une transition permise après l'autre.</summary>
    private static async Task TerminerTicketAsync(IPage page, string numero)
    {
        await page.GetByRole(AriaRole.Tab, new() { Name = "Kanban" }).ClickAsync();
        var carte = page.Locator($"li.kanban-carte[data-ticket='{numero}']");
        await Expect(carte).ToBeVisibleAsync(Visible);
        foreach (var (libelle, code) in CheminTicket)
        {
            await carte.Locator("select").SelectOptionAsync(new SelectOptionValue { Label = libelle });
            await Expect(page.Locator($"section.kanban-col[data-statut='{code}'] li.kanban-carte[data-ticket='{numero}']")).ToBeVisibleAsync(Visible);
        }
    }

    /// <summary>Le projet figure-t-il dans la liste « Projets » de l'utilisateur (toutes les pages parcourues) ?</summary>
    private static async Task<bool> EstListeAsync(IBrowserContext ctx, Guid id)
    {
        var page = await OuvrirAsync(ctx, "/projets");
        try
        {
            for (var n = 1; n <= 50; n++)
            {
                await Expect(page.Locator("table.table-gp, .empty-state").First).ToBeVisibleAsync(Visible);
                if (await page.Locator($"a[href$='projets/{id}']").CountAsync() > 0)
                {
                    return true;
                }

                var suivante = page.Locator(".fiche-pagination button").Last;
                if (await page.Locator(".fiche-pagination").CountAsync() == 0 || await suivante.IsDisabledAsync())
                {
                    return false;
                }

                await suivante.ClickAsync();
                await Expect(page.Locator(".fiche-pagination [role=status]")).ToContainTextAsync((n + 1).ToString(CultureInfo.InvariantCulture), new() { Timeout = 30000 });
            }

            return false;
        }
        finally
        {
            await page.CloseAsync();
        }
    }

    private static async Task<(int Projets, decimal AvancementPct)> LireTableauAsync(IBrowserContext ctx, string division)
    {
        var page = await OuvrirAsync(ctx, "/portefeuille");
        try
        {
            var ligne = page.Locator($"#rp-divisions tbody tr[data-division='{division}']");
            await Expect(ligne).ToBeVisibleAsync(Visible);
            var cellules = await ligne.Locator("td").AllInnerTextsAsync(); // projets, en retard, avancement, ...
            var projets = int.Parse(cellules[0].Trim(), CultureInfo.InvariantCulture);
            var pct = decimal.Parse(Regex.Match(cellules[2], @"[\d.,]+").Value.Replace(',', '.'), CultureInfo.InvariantCulture);
            return (projets, pct);
        }
        finally
        {
            await page.CloseAsync();
        }
    }

    private static async Task Etape(string nom, Func<Task> action)
    {
        try
        {
            await action();
        }
        catch (Exception e) when (e is PlaywrightException or InvalidOperationException)
        {
            throw new Xunit.Sdk.XunitException($"Étape « {nom} » en échec : {e.Message}", e);
        }
    }
}
