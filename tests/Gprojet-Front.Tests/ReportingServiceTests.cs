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

/// <summary>Tableau de bord du Chef de service (P8-T04) : endpoint dédié, listes d'action et états des widgets.</summary>
[Trait("Category", "Reporting")]
public sealed class ReportingServiceTests : BunitContext
{
    private sealed class Simule(Func<HttpRequestMessage, Task<HttpResponseMessage>> f) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct) => f(r);
    }

    private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);
    private static readonly DateOnly J = new(2026, 3, 4);
    private string? _chemin;
    private Func<HttpRequestMessage, Task<HttpResponseMessage>> _reponse = _ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));

    public ReportingServiceTests()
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

    private static TableauDeBordServiceDto Dto(bool vide = false) => vide
        ? new(J, [], [], [], [], [], [])
        : new(J,
            [new(Guid.NewGuid(), "P-1", "Projet un", MeteoProjet.Rouge, 40m, J.AddDays(-10), 10, 1, false)],
            [new(Guid.NewGuid(), "P-2", "Sans équipe", PrioriteProjet.Haute, null)],
            [new(Guid.NewGuid(), "Alami Sara", 2, 3.75m, 5m)],
            [new(Guid.NewGuid(), "Alami Sara", J.AddDays(-14), 8m, 4)],
            [new(Guid.NewGuid(), Guid.NewGuid(), "P-1", "1.2", "Tâche critique", true, 1, J, "Alami Sara")],
            [new(Guid.NewGuid(), Guid.NewGuid(), "P-1", "TCK-7", "Bug", PrioriteProjet.Critique, J.AddDays(-2), 2, null)]);

    private IRenderedComponent<TableauDeBordChefService> Rendre(HttpStatusCode? echec = null, bool vide = false)
    {
        _reponse = _ => echec is { } e ? Task.FromResult(new HttpResponseMessage(e)) : Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(Dto(vide), options: Web) });
        var cut = Render<TableauDeBordChefService>();
        cut.WaitForState(() => cut.FindAll("[data-etat=chargement]").Count == 0 && cut.FindAll("[role=status]").Count == 0, TimeSpan.FromSeconds(5));
        return cut;
    }

    [Fact]
    public void La_page_appelle_l_endpoint_service_et_affiche_les_listes_d_action()
    {
        var cut = Rendre();

        _chemin.Should().Be("/api/reporting/service");
        cut.Find("h1").TextContent.Should().Be("Tableau de bord du service");
        foreach (var carte in new[] { "projets", "equipes", "feuilles", "taches", "tickets" })
        {
            cut.Find($"#rp-stat-{carte} .stat-value").TextContent.Should().Be("1");
        }

        cut.FindAll("#rp-projets tbody tr").Should().HaveCount(1);
        cut.Find("#rp-equipes tbody th").TextContent.Should().Contain("P-2");
        cut.FindAll("tr[data-agent='Alami Sara'] td").Select(c => c.TextContent.Replace(' ', ' ').Trim())
            .Should().Equal("2", "3,75 j-h", "5 j-h");
        cut.Find("#rp-feuilles tbody").TextContent.Should().Contain("8 h").And.Contain("4 j");
        cut.Find("#rp-taches tbody").TextContent.Should().Contain("Tâche critique").And.Contain("Oui");
        cut.Find("#rp-tickets tbody").TextContent.Should().Contain("TCK-7").And.Contain("2 j");
        cut.Find("section[aria-labelledby=rp-t-projets]").GetAttribute("data-etat").Should().Be("pret");
    }

    [Fact]
    public void Sans_donnee_les_widgets_sont_vides()
    {
        var cut = Rendre(vide: true);

        cut.FindAll("[data-etat=vide]").Should().HaveCount(6);
        cut.Markup.Should().Contain("Aucun ticket en retard.");
    }

    [Fact]
    public void En_erreur_les_widgets_proposent_de_reessayer()
    {
        var cut = Rendre(HttpStatusCode.InternalServerError);

        cut.FindAll("[data-etat=erreur]").Should().HaveCount(6);
    }

    [Fact]
    public void Un_refus_403_affiche_le_message_du_chef_de_service()
    {
        var cut = Rendre(HttpStatusCode.Forbidden);

        cut.Find("[role=alert]").TextContent.Should().Contain("réservé au Chef de service");
        cut.FindAll(".widget-reporting").Should().BeEmpty();
    }
}
