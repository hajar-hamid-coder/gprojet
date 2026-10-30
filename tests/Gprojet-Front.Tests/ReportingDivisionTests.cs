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

/// <summary>Tableau de bord du Chef de division (P8-T03) : endpoint dédié, comparatif des services et états des widgets.</summary>
[Trait("Category", "Reporting")]
public sealed class ReportingDivisionTests : BunitContext
{
    private sealed class Simule(Func<HttpRequestMessage, Task<HttpResponseMessage>> f) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct) => f(r);
    }

    private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);
    private static readonly DateOnly J = new(2026, 3, 4);
    private string? _chemin;
    private Func<HttpRequestMessage, Task<HttpResponseMessage>> _reponse = _ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));

    public ReportingDivisionTests()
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

    private static TableauDeBordDirecteurDto Dto(bool vide = false) => vide
        ? new(J, 0, new Dictionary<StatutDeProjet, int>(), new Dictionary<MeteoProjet, int>(), [], [], [], [], [], [])
        : new(J, 3,
            new Dictionary<StatutDeProjet, int> { [StatutDeProjet.EnCours] = 3 },
            new Dictionary<MeteoProjet, int> { [MeteoProjet.Vert] = 3 },
            [new(Guid.NewGuid(), "Service Un", 2, 0, 50m, 16m, 8m, 8m, -8m)],
            [new(Guid.NewGuid(), "NA-1", "A affecter", "Service Un", 4)],
            [], [], [], []);

    private IRenderedComponent<TableauDeBordDivision> Rendre(HttpStatusCode? echec = null, bool vide = false)
    {
        _reponse = _ => echec is { } e ? Task.FromResult(new HttpResponseMessage(e)) : Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(Dto(vide), options: Web) });
        var cut = Render<TableauDeBordDivision>();
        cut.WaitForState(() => cut.FindAll("[data-etat=chargement]").Count == 0 && cut.FindAll("[role=status]").Count == 0, TimeSpan.FromSeconds(5));
        return cut;
    }

    [Fact]
    public void La_page_appelle_l_endpoint_division_et_affiche_les_services()
    {
        var cut = Rendre();

        _chemin.Should().Be("/api/reporting/division");
        cut.Find("h1").TextContent.Should().Be("Tableau de bord de la division");
        cut.Find("#rp-stat-projets .stat-value").TextContent.Should().Be("3");
        cut.Find("#rp-divisions caption").TextContent.Should().Be("Comparatif et charge des services");
        cut.FindAll("tr[data-division='Service Un'] td").Select(c => c.TextContent.Replace(' ', ' ').Trim())
            .Should().Equal("2", "0", "50 %", "16 j-h", "8 j-h", "8 j-h", "-8 j-h");
        cut.FindAll("#rp-non-affectes tbody tr").Should().HaveCount(1);
        cut.Find("section[aria-labelledby=rp-t-statut]").GetAttribute("data-etat").Should().Be("pret");
    }

    [Fact]
    public void Sans_donnee_les_widgets_sont_vides()
    {
        var cut = Rendre(vide: true);

        cut.Find("section[aria-labelledby=rp-t-divisions]").GetAttribute("data-etat").Should().Be("vide");
        cut.Markup.Should().Contain("Aucun service avec des projets.");
    }

    [Fact]
    public void En_erreur_les_widgets_proposent_de_reessayer()
    {
        var cut = Rendre(HttpStatusCode.InternalServerError);

        cut.FindAll("[data-etat=erreur]").Should().HaveCount(8);
    }

    [Fact]
    public void Un_refus_403_affiche_le_message_du_chef_de_division()
    {
        var cut = Rendre(HttpStatusCode.Forbidden);

        cut.Find("[role=alert]").TextContent.Should().Contain("réservé au Chef de division");
        cut.FindAll(".widget-reporting").Should().BeEmpty();
    }
}
