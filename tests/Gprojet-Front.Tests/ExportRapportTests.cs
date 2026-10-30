using System.Globalization;
using System.Net;
using Bunit;
using FluentAssertions;
using Gprojet.Front.Api;
using Gprojet.Front.Components;
using Gprojet.Front.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Gprojet.Front.Tests;

/// <summary>Boutons d'export Excel / PDF (P8-T07) : appel de l'endpoint par le client typé, téléchargement et erreur affichée.</summary>
[Trait("Category", "Reporting")]
public sealed class ExportRapportTests : BunitContext
{
    private sealed class Simule(Func<HttpRequestMessage, HttpResponseMessage> f) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct) => Task.FromResult(f(r));
    }

    private string? _requete;
    private HttpStatusCode _statut = HttpStatusCode.OK;

    public ExportRapportTests()
    {
        CultureInfo.CurrentUICulture = CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-MA");
        Services.AddLocalization();
        Services.AddLogging();
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton<ChargementService>();
        Services.AddSingleton<NotificationUiService>();
        Services.AddSingleton<GestionnaireErreursUi>();
        Services.AddSingleton(new ReportingApiClient(new HttpClient(new Simule(r =>
        {
            _requete = r.RequestUri!.PathAndQuery;
            return new HttpResponseMessage(_statut) { Content = new ByteArrayContent([1, 2, 3]) };
        })) { BaseAddress = new Uri("http://localhost/") }));
        Services.AddSingleton<ReportingService>();
    }

    [Fact]
    public void Le_bouton_Excel_appelle_l_export_avec_l_entite_et_declenche_le_telechargement()
    {
        var entite = Guid.NewGuid();
        var cut = Render<ExportRapport>(p => p.Add(c => c.Rapport, "division").Add(c => c.Entite, entite));

        cut.Find("#export-xlsx").Click();

        cut.WaitForAssertion(() => JSInterop.Invocations.Should().ContainSingle(i => i.Identifier == "gpTelecharger"));
        _requete.Should().Be($"/api/reporting/export/division?format=xlsx&entite={entite}");
        JSInterop.Invocations["gpTelecharger"].Single().Arguments[0].Should().Be("rapport-division.xlsx");
    }

    [Fact]
    public void Le_bouton_PDF_utilise_le_format_pdf_et_un_refus_est_affiche()
    {
        _statut = HttpStatusCode.Forbidden;
        var cut = Render<ExportRapport>(p => p.Add(c => c.Rapport, "service"));

        cut.Find("#export-pdf").Click();

        cut.WaitForAssertion(() => cut.Find("[role=alert]").TextContent.Should().NotBeEmpty());
        _requete.Should().Be("/api/reporting/export/service?format=pdf");
        JSInterop.Invocations.Should().NotContain(i => i.Identifier == "gpTelecharger");
        cut.Find("#export-pdf").HasAttribute("disabled").Should().BeFalse();
    }
}
