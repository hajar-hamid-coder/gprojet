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

/// <summary>Tableau de bord du Directeur (P8-T02) : valeurs du DTO et états chargement / vide / erreur de chaque widget.</summary>
[Trait("Category", "Reporting")]
public sealed class ReportingDirecteurTests : BunitContext
{
    private sealed class Simule(Func<HttpRequestMessage, Task<HttpResponseMessage>> f) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct) => f(r);
    }

    private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);
    private static readonly string[] Widgets = ["statut", "meteo", "divisions", "non-affectes", "retards", "validations", "jalons", "risques"];
    private static readonly Guid Projet = Guid.NewGuid();
    private static readonly DateOnly J = new(2026, 3, 4);

    private Func<HttpRequestMessage, Task<HttpResponseMessage>> _reponse = _ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));

    public ReportingDirecteurTests()
    {
        CultureInfo.CurrentUICulture = CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-MA");
        Services.AddLocalization();
        Services.AddLogging();
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton<ChargementService>();
        Services.AddSingleton<NotificationUiService>();
        Services.AddSingleton<GestionnaireErreursUi>();
        Services.AddSingleton(new ReportingApiClient(new HttpClient(new Simule(r => _reponse(r))) { BaseAddress = new Uri("http://localhost/") }));
        Services.AddSingleton<ReportingService>();
    }

    private static TableauDeBordDirecteurDto Dto() => new(
        J, 7,
        new Dictionary<StatutDeProjet, int> { [StatutDeProjet.EnCours] = 5, [StatutDeProjet.Brouillon] = 2 },
        new Dictionary<MeteoProjet, int> { [MeteoProjet.Vert] = 4, [MeteoProjet.Rouge] = 3 },
        [new(Guid.NewGuid(), "Division Alpha", 4, 1, 42.5m, 10m, 6.25m, 3.75m, -3.75m)],
        [new(Projet, "NA-1", "Projet orphelin", "Division Beta", 6), new(Guid.NewGuid(), "NA-2", "Autre", "Division Beta", 2)],
        [new(Projet, "RT-1", "Projet en retard", MeteoProjet.Rouge, 40m, J.AddDays(-10), 10, 1, false)],
        [new(Guid.NewGuid(), Projet, "RT-1", "Phase conception", "Valideur Un", 3)],
        [new(Guid.NewGuid(), Projet, "RT-1", "Mise en production", J.AddDays(20), 20, 30)],
        [new(Guid.NewGuid(), Projet, "RT-1", "Perte du prestataire", 20, null, "Resp Un")]);

    private static TableauDeBordDirecteurDto Vide() => new(J, 0, new Dictionary<StatutDeProjet, int>(), new Dictionary<MeteoProjet, int>(), [], [], [], [], [], []);

    private static Task<HttpResponseMessage> Json<T>(T v) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(v, options: Web) });

    private IRenderedComponent<TableauDeBordDirecteur> Rendre(TableauDeBordDirecteurDto dto)
    {
        _reponse = _ => Json(dto);
        var cut = Render<TableauDeBordDirecteur>();
        cut.WaitForState(() => cut.FindAll("[data-etat=chargement]").Count == 0);
        return cut;
    }

    private static string Etat(IRenderedComponent<TableauDeBordDirecteur> cut, string widget) =>
        cut.Find($"section[aria-labelledby=rp-t-{widget}]").GetAttribute("data-etat")!;

    [Fact]
    public void Les_cartes_et_les_tableaux_affichent_les_valeurs_du_dto()
    {
        var cut = Rendre(Dto());

        cut.Find("#rp-stat-projets .stat-value").TextContent.Should().Be("7");
        cut.Find("#rp-stat-retards .stat-value").TextContent.Should().Be("1");
        cut.Find("#rp-stat-non-affectes .stat-value").TextContent.Should().Be("2");
        cut.Find("#rp-stat-validations .stat-value").TextContent.Should().Be("1");
        cut.Find("#rp-stat-jalons .stat-value").TextContent.Should().Be("1");
        cut.Find("#rp-stat-risques .stat-value").TextContent.Should().Be("1");

        var cellules = cut.FindAll("tr[data-division='Division Alpha'] td").Select(c => c.TextContent.Replace(' ', ' ').Trim()).ToList();
        cellules.Should().Equal("4", "1", "42,5 %", "10 j-h", "6,25 j-h", "3,75 j-h", "-3,75 j-h");
        cut.FindAll("#rp-non-affectes tbody tr").Should().HaveCount(2);
        cut.Find("#rp-non-affectes tbody tr a").GetAttribute("href").Should().Be($"projets/{Projet}");
        cut.Find("#rp-retards tbody tr").TextContent.Should().Contain("RT-1").And.Contain("40 %").And.Contain("10 j");
        cut.Find("#rp-validations tbody tr").TextContent.Should().Contain("Phase conception").And.Contain("Valideur Un").And.Contain("3 j");
        cut.Find("#rp-jalons tbody tr").TextContent.Should().Contain("Mise en production").And.Contain("30 jours");
        cut.Find("#rp-risques tbody tr").TextContent.Should().Contain("Perte du prestataire").And.Contain("20").And.Contain("Resp Un");
        Widgets.Should().OnlyContain(w => Etat(cut, w) == "pret");
    }

    [Fact]
    public void Les_graphiques_recoivent_les_donnees_du_dto()
    {
        Rendre(Dto());

        var tracages = JSInterop.Invocations.Where(i => i.Identifier == "gpGraphiques.tracer").Select(i => JsonSerializer.Serialize(i.Arguments[1], Web)).ToList();
        tracages.Should().HaveCount(3);
        tracages.Should().Contain(j => j.Contains("\"type\":\"doughnut\"") && j.Contains("--blue") && j.Contains("[2,5]"));
        tracages.Should().Contain(j => j.Contains("\"type\":\"bar\"") && j.Contains("Division Alpha") && j.Contains("[10]") && j.Contains("--accent"));
    }

    [Fact]
    public void Sans_donnee_chaque_widget_est_vide_et_les_cartes_valent_zero()
    {
        var cut = Rendre(Vide());

        Widgets.Should().OnlyContain(w => Etat(cut, w) == "vide");
        cut.FindAll(".widget-reporting .empty-state").Should().HaveCount(Widgets.Length);
        cut.Find("#rp-stat-projets .stat-value").TextContent.Should().Be("0");
        cut.FindAll("table.table-gp").Should().BeEmpty();
    }

    [Fact]
    public void Pendant_le_chargement_chaque_widget_indique_le_chargement()
    {
        var attente = new TaskCompletionSource<HttpResponseMessage>();
        _reponse = _ => attente.Task;

        var cut = Render<TableauDeBordDirecteur>();

        Widgets.Should().OnlyContain(w => Etat(cut, w) == "chargement");
        cut.FindAll(".widget-reporting [role=status]").Should().HaveCount(Widgets.Length);
        cut.Find("#rp-stat-projets .stat-value").TextContent.Should().Be("-");
        attente.SetResult(new HttpResponseMessage(HttpStatusCode.NotFound));
    }

    [Fact]
    public void En_erreur_chaque_widget_propose_de_reessayer_et_le_clic_recharge()
    {
        _reponse = _ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.InternalServerError));
        var cut = Render<TableauDeBordDirecteur>();
        cut.WaitForState(() => cut.FindAll("[data-etat=erreur]").Count == Widgets.Length);
        cut.FindAll(".widget-reporting button").Should().HaveCount(Widgets.Length);

        _reponse = _ => Json(Dto());
        cut.Find(".widget-reporting button").Click();
        cut.WaitForState(() => cut.FindAll("[data-etat=pret]").Count == Widgets.Length);

        cut.Find("#rp-stat-projets .stat-value").TextContent.Should().Be("7");
    }

    [Fact]
    public void Un_refus_403_affiche_le_message_sans_widget()
    {
        _reponse = _ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.Forbidden));

        var cut = Render<TableauDeBordDirecteur>();
        cut.WaitForState(() => cut.FindAll("[role=alert]").Count > 0);

        cut.Find("[role=alert]").TextContent.Should().Contain("réservé au Directeur");
        cut.FindAll(".widget-reporting").Should().BeEmpty();
    }
}
