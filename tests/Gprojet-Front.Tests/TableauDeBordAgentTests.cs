using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Bunit;
using FluentAssertions;
using Gprojet.Backend.Contracts.Projets;
using Gprojet.Backend.Contracts.Reporting;
using Gprojet.Front.Api;
using Gprojet.Front.Pages.Reporting;
using Gprojet.Front.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Gprojet.Front.Tests;

/// <summary>Tableau de bord de l'Agent (P8-T05) : endpoint dédié, prochaine tâche, tickets, temps de la semaine, échéances et états des widgets.</summary>
[Trait("Category", "Reporting")]
public sealed class TableauDeBordAgentTests : BunitContext
{
    private sealed class Simule(Func<HttpRequestMessage, Task<HttpResponseMessage>> f) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct) => f(r);
    }

    private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);
    private static readonly DateOnly J = new(2026, 3, 4);
    private string? _chemin;
    private Func<HttpRequestMessage, Task<HttpResponseMessage>> _reponse = _ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));

    public TableauDeBordAgentTests()
    {
        CultureInfo.CurrentUICulture = CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-MA");
        Services.AddLocalization();
        Services.AddLogging();
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton<ChargementService>();
        Services.AddSingleton<NotificationUiService>();
        Services.AddSingleton<GestionnaireErreursUi>();
        Services.AddSingleton(new ReportingApiClient(new HttpClient(new Simule(r => { _chemin = r.RequestUri!.AbsolutePath; return _reponse(r); })) { BaseAddress = new Uri("http://localhost/") }));
        Services.AddSingleton<ReportingService>();
    }

    private static TableauDeBordAgentDto Dto(bool vide = false) => vide
        ? new(J, new(J, 0m, 5m), [], [], [])
        : new(J, new(J, 1.5m, 5m),
            [
                new(Guid.NewGuid(), Guid.NewGuid(), "P-1", "1.2", "Ma prochaine", PrioriteProjet.Critique, 10m, 2m, J.AddDays(3)),
                new(Guid.NewGuid(), Guid.NewGuid(), "P-1", "1.3", "Ensuite", PrioriteProjet.Basse, 0m, 1m, null),
            ],
            [new(Guid.NewGuid(), Guid.NewGuid(), "P-1", "TCK-7", "Bug bloquant", PrioriteProjet.Haute, true, "Ouvert", J.AddDays(-2))],
            [new(false, Guid.NewGuid(), Guid.NewGuid(), "P-1", "1.2", "Ma prochaine", J.AddDays(3), 3), new(true, Guid.NewGuid(), Guid.NewGuid(), "P-1", "TCK-7", "Bug bloquant", J.AddDays(-2), -2)]);

    private IRenderedComponent<TableauDeBordAgent> Rendre(HttpStatusCode? echec = null, bool vide = false)
    {
        _reponse = _ => echec is { } e ? Task.FromResult(new HttpResponseMessage(e)) : Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(Dto(vide), options: Web) });
        var cut = Render<TableauDeBordAgent>();
        cut.WaitForState(() => cut.FindAll("[data-etat=chargement]").Count == 0 && cut.FindAll("[role=status]").Count == 0, TimeSpan.FromSeconds(5));
        return cut;
    }

    [Fact]
    public void La_page_appelle_l_endpoint_agent_et_affiche_ses_listes()
    {
        var cut = Rendre();

        _chemin.Should().Be("/api/reporting/agent");
        cut.Find("h1").TextContent.Should().Be("Mon tableau de bord");
        cut.Find("#rp-stat-taches .stat-value").TextContent.Should().Be("2");
        cut.Find("#rp-stat-tickets .stat-value").TextContent.Should().Be("1");
        cut.Find("#rp-stat-echeances .stat-value").TextContent.Should().Be("2");
        cut.Find("#rp-stat-temps .stat-value").TextContent.Replace(' ', ' ').Should().Be("1,5 j-h");

        var lignes = cut.FindAll("#rp-taches tbody tr");
        lignes.Should().HaveCount(2);
        lignes[0].GetAttribute("data-prochaine").Should().Be("oui");
        lignes[0].TextContent.Should().Contain("Ma prochaine").And.Contain("Prochaine");
        lignes[1].TextContent.Should().NotContain("Prochaine");
        cut.Find("#rp-tickets tbody").TextContent.Should().Contain("TCK-7").And.Contain("Bloquant");
        cut.Find("#rp-temps").TextContent.Replace(' ', ' ').Should().Contain("1,5 j-h").And.Contain("5 j-h");
        cut.Find("#rp-echeances tbody").TextContent.Should().Contain("Dans 3 j").And.Contain("En retard de 2 j");
        cut.Find("section[aria-labelledby=rp-t-taches]").GetAttribute("data-etat").Should().Be("pret");
    }

    [Fact]
    public void Sans_donnee_les_listes_sont_vides()
    {
        var cut = Rendre(vide: true);

        cut.FindAll("[data-etat=vide]").Should().HaveCount(3);
        cut.Markup.Should().Contain("Aucun ticket ouvert ne vous est assigné.");
    }

    [Fact]
    public void En_erreur_les_widgets_proposent_de_reessayer()
    {
        var cut = Rendre(HttpStatusCode.InternalServerError);

        cut.FindAll("[data-etat=erreur]").Should().HaveCount(4);
    }

    [Fact]
    public void Un_refus_403_affiche_le_message_reserve_aux_agents()
    {
        var cut = Rendre(HttpStatusCode.Forbidden);

        cut.Find("[role=alert]").TextContent.Should().Contain("réservé aux agents");
        cut.FindAll(".widget-reporting").Should().BeEmpty();
    }
}
