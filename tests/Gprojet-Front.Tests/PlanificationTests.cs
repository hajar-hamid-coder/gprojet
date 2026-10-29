using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Bunit;
using FluentAssertions;
using Gprojet.Backend.Contracts.Planification;
using Gprojet.Backend.Contracts.Projets;
using Gprojet.Front.Api;
using Gprojet.Front.Pages.Planification;
using Gprojet.Front.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Gprojet.Front.Tests;

/// <summary>Planification d'un projet (liste hiérarchique, Kanban, fiches) et « mon travail » (P6-T10, H-108).</summary>
[Trait("Category", "Planification")]
public sealed class PlanificationTests : BunitContext
{
    private sealed class Simule(Func<HttpRequestMessage, string?, HttpResponseMessage> f) : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct) =>
            f(r, r.Content is null ? null : await r.Content.ReadAsStringAsync(ct));
    }

    private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);
    private static readonly Guid ProjetId = Guid.NewGuid();
    private static readonly Guid PhaseId = Guid.NewGuid();
    private static readonly Guid TacheId = Guid.NewGuid();
    private static readonly Guid WfId = Guid.NewGuid();

    private static StatutWorkflowDto Statut(string code, CategorieDeStatut cat, short ordre, bool initial = false) =>
        new(Guid.NewGuid(), WfId, code, code.ToLowerInvariant() + " lib", cat, null, ordre, initial, 1);

    private readonly StatutWorkflowDto _ouvert = Statut("OUVERT", CategorieDeStatut.AFaire, 1, true);
    private readonly StatutWorkflowDto _enCours = Statut("ENCOURS", CategorieDeStatut.EnCours, 2);
    private readonly StatutWorkflowDto _termine = Statut("TERMINE", CategorieDeStatut.Termine, 3);
    private readonly TicketDto _ticket;
    private readonly List<(HttpMethod Methode, string Url, string? Corps)> _requetes = [];
    private MaTacheDto? _prochaine;
    private List<TicketDto> _mesTickets = [];

    public PlanificationTests()
    {
        CultureInfo.CurrentUICulture = CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-MA");
        Services.AddLocalization();
        Services.AddLogging();
        JSInterop.Mode = JSRuntimeMode.Loose;
        _ticket = Ticket("PRJ-T1", _ouvert.Id);
        Services.AddSingleton<ChargementService>();
        Services.AddSingleton<NotificationUiService>();
        Services.AddSingleton<GestionnaireErreursUi>();
        HttpClient Client() => new(new Simule(Repondre)) { BaseAddress = new Uri("http://localhost/") };
        Services.AddSingleton(new PlanificationApiClient(Client()));
        Services.AddSingleton(new ProjetsApiClient(Client()));
        Services.AddSingleton<PlanificationService>();
        Services.AddSingleton<ProjetsService>();
        Services.AjouterChronometreVide();
    }

    private static TicketDto Ticket(string numero, Guid statutId) =>
        new(Guid.NewGuid(), ProjetId, TacheId, numero, Guid.NewGuid(), statutId, "Corriger " + numero, null, PrioriteProjet.Haute, null, 1, false,
            null, null, null, null, null, null, null, Guid.NewGuid(), 7);

    private static TacheDto Tache(Guid id, string wbs, string titre, Guid statutId, PrioriteProjet p = PrioriteProjet.Normale) =>
        new(id, ProjetId, PhaseId, wbs, titre, null, 1, ModeDExecution.Sequentielle, p, statutId, null, null, null, null, null, null, null, 0m, false, false, null, 1);

    private static HttpResponseMessage Json<T>(T valeur) => new(HttpStatusCode.OK) { Content = JsonContent.Create(valeur, options: Web) };

    private HttpResponseMessage Repondre(HttpRequestMessage r, string? corps)
    {
        _requetes.Add((r.Method, r.RequestUri!.AbsolutePath, corps));
        var chemin = r.RequestUri.AbsolutePath;
        if (chemin == $"/api/projets/{ProjetId}")
        {
            return Json(new ProjetDto(ProjetId, "PRJ", "Portail", null, null, null, Guid.NewGuid(), PrioriteProjet.Normale, StatutDeProjet.EnCours,
                ClassificationProjet.Interne, Guid.NewGuid(), Guid.NewGuid(), null, null, null, null, [], 1));
        }

        if (chemin.EndsWith("/phases", StringComparison.Ordinal))
        {
            return Json(new[] { new PhaseDto(PhaseId, ProjetId, null, "Réalisation", null, 1, StatutDePhase.EnCours, ModeEnchainementPhase.Sequentiel, null, null, null, null, null, 1, []) });
        }

        if (chemin.EndsWith("/taches", StringComparison.Ordinal))
        {
            return Json(new[] { Tache(TacheId, "1.1", "Développer le module", _enCours.Id) });
        }

        if (chemin.EndsWith("/tickets/transitions-autorisees", StringComparison.Ordinal))
        {
            // Un membre : ouvert -> en cours -> terminé ; jamais ouvert -> terminé.
            return Json(new[]
            {
                new TransitionAutoriseeDto(Guid.NewGuid(), ProjetId, _ouvert.Id, _enCours.Id, "Prendre"),
                new TransitionAutoriseeDto(Guid.NewGuid(), ProjetId, _enCours.Id, _termine.Id, "Finir"),
            });
        }

        if (chemin.EndsWith("/transition", StringComparison.Ordinal))
        {
            return Json(_ticket with { StatutId = _enCours.Id, Version = 8 });
        }

        if (chemin.EndsWith("/tickets", StringComparison.Ordinal) && chemin.StartsWith("/api/projets/", StringComparison.Ordinal))
        {
            return Json(new[] { _ticket });
        }

        if (chemin.EndsWith("/planning", StringComparison.Ordinal))
        {
            return Json(Array.Empty<PlanningTacheDto>());
        }

        if (chemin.EndsWith("/dependances", StringComparison.Ordinal))
        {
            return Json(Array.Empty<DependanceDto>());
        }

        if (chemin == "/api/planification/workflows")
        {
            return Json(new[] { new WorkflowDto(WfId, "WF_TICKET", "Ticket", TypeDElement.Ticket, true, [], [_ouvert, _enCours, _termine], [], 1) });
        }

        if (chemin == "/api/moi/prochaine-tache")
        {
            return _prochaine is null ? new HttpResponseMessage(HttpStatusCode.NoContent) : Json(_prochaine);
        }

        if (chemin == "/api/moi/tickets")
        {
            return Json(_mesTickets);
        }

        return new HttpResponseMessage(HttpStatusCode.NotFound);
    }

    private IRenderedComponent<PlanificationProjet> RendreKanban()
    {
        var cut = Render<PlanificationProjet>(p => p.Add(c => c.ProjetId, ProjetId));
        cut.WaitForState(() => cut.FindAll("[role=tab]").Count == 4);
        cut.FindAll("[role=tab]")[1].Click();
        return cut;
    }

    [Fact]
    public void Un_depot_vers_une_colonne_non_autorisee_est_refuse_visuellement_et_n_est_pas_envoye()
    {
        var cut = RendreKanban();

        cut.Find("li[data-ticket='PRJ-T1']").TriggerEvent("ondragstart", new Microsoft.AspNetCore.Components.Web.DragEventArgs());
        var colonne = cut.Find("section[data-statut='TERMINE']");
        colonne.TriggerEvent("ondragenter", new Microsoft.AspNetCore.Components.Web.DragEventArgs());
        cut.Find("section[data-statut='TERMINE']").ClassList.Should().Contain("refuse");
        cut.Find("section[data-statut='ENCOURS']").ClassList.Should().NotContain("refuse");

        cut.Find("section[data-statut='TERMINE']").TriggerEvent("ondrop", new Microsoft.AspNetCore.Components.Web.DragEventArgs());

        cut.Find("p[role=alert]").TextContent.Should().Contain("PRJ-T1").And.Contain("termine lib");
        _requetes.Should().NotContain(r => r.Methode == HttpMethod.Post, "la transition refusée n'est jamais envoyée");
        cut.Find("section[data-statut='OUVERT']").QuerySelector("li[data-ticket='PRJ-T1']").Should().NotBeNull("la carte reste dans sa colonne");
    }

    [Fact]
    public void Un_depot_vers_une_colonne_autorisee_envoie_la_transition_avec_la_version_du_ticket()
    {
        var cut = RendreKanban();

        cut.Find("li[data-ticket='PRJ-T1']").TriggerEvent("ondragstart", new Microsoft.AspNetCore.Components.Web.DragEventArgs());
        cut.Find("section[data-statut='ENCOURS']").TriggerEvent("ondragenter", new Microsoft.AspNetCore.Components.Web.DragEventArgs());
        cut.Find("section[data-statut='ENCOURS']").ClassList.Should().Contain("autorise");
        cut.Find("section[data-statut='ENCOURS']").TriggerEvent("ondrop", new Microsoft.AspNetCore.Components.Web.DragEventArgs());

        cut.WaitForAssertion(() => _requetes.Should().ContainSingle(r => r.Methode == HttpMethod.Post));
        var post = _requetes.Single(r => r.Methode == HttpMethod.Post);
        post.Url.Should().EndWith($"/tickets/{_ticket.Id}/transition");
        post.Corps.Should().Contain(_enCours.Id.ToString()).And.Contain("\"version\":7");
    }

    [Fact]
    public void L_alternative_clavier_ne_propose_que_les_statuts_permis_et_applique_la_meme_regle()
    {
        var cut = RendreKanban();

        var options = cut.Find("li[data-ticket='PRJ-T1'] select").QuerySelectorAll("option").Select(o => o.TextContent.Trim()).ToList();
        options.Should().Equal("Déplacer vers...", "encours lib");

        cut.Find("li[data-ticket='PRJ-T1'] select").Change(_enCours.Id.ToString());
        cut.WaitForAssertion(() => _requetes.Should().ContainSingle(r => r.Methode == HttpMethod.Post));
    }

    [Fact]
    public void La_liste_hierarchique_montre_phase_tache_ticket_et_se_replie()
    {
        var cut = Render<PlanificationProjet>(p => p.Add(c => c.ProjetId, ProjetId));
        cut.WaitForState(() => cut.FindAll("tr[data-niveau]").Count > 0);

        cut.FindAll("tr[data-niveau]").Select(r => r.GetAttribute("data-niveau")).Should().Equal("phase", "tache", "ticket");
        cut.Find("tr[data-niveau=tache]").TextContent.Should().Contain("1.1").And.Contain("Développer le module");

        cut.Find("tr[data-niveau=tache] button.bascule").Click();
        cut.FindAll("tr[data-niveau=ticket]").Should().BeEmpty();
        cut.Find("tr[data-niveau=phase] button.bascule").GetAttribute("aria-expanded").Should().Be("true");
    }

    [Fact]
    public void Les_fiches_tache_et_ticket_s_ouvrent_depuis_la_liste()
    {
        var cut = Render<PlanificationProjet>(p => p.Add(c => c.ProjetId, ProjetId));
        cut.WaitForState(() => cut.FindAll("tr[data-niveau]").Count > 0);

        cut.Find("tr[data-niveau=tache] .lien-fiche").Click();
        cut.Find("[role=dialog]").TextContent.Should().Contain("Développer le module").And.Contain("PRJ-T1");

        cut.Find("[role=dialog] .lien-fiche").Click();
        cut.Find("[role=dialog]").TextContent.Should().Contain("Corriger PRJ-T1");
    }

    [Fact]
    public void Une_erreur_de_chargement_affiche_un_etat_d_erreur_avec_reessayer()
    {
        var cut = Render<PlanificationProjet>(p => p.Add(c => c.ProjetId, Guid.NewGuid()));

        cut.WaitForState(() => cut.FindAll("[role=alert]").Count > 0);
        cut.Find("[role=alert] button").TextContent.Should().Contain("Réessayer");
    }

    [Fact]
    public void Ma_prochaine_tache_affiche_la_tache_prete_la_plus_prioritaire_renvoyee_par_l_API()
    {
        _prochaine = new MaTacheDto(Tache(TacheId, "2.3", "Migrer la base", _ouvert.Id, PrioriteProjet.Critique), "PRJ");
        _mesTickets = [_ticket];

        var cut = Render<MesTaches>();
        cut.WaitForState(() => cut.FindAll("[data-tache]").Count == 1);

        var carte = cut.Find("[data-tache='2.3']");
        carte.TextContent.Should().Contain("Migrer la base").And.Contain("PRJ 2.3").And.Contain("Critique");
        carte.QuerySelector("a")!.GetAttribute("href").Should().Be($"projets/{ProjetId}/planification");
        cut.Find("table tbody tr").TextContent.Should().Contain("PRJ-T1").And.Contain("ouvert lib");
    }

    [Fact]
    public void Sans_tache_prete_ni_ticket_les_etats_vides_sont_affiches()
    {
        var cut = Render<MesTaches>();
        cut.WaitForState(() => cut.FindAll(".empty-state").Count == 2);

        cut.FindAll("[data-tache]").Should().BeEmpty();
        cut.Markup.Should().Contain("Aucune tâche prête");
    }
}
