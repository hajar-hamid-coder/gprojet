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
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace Gprojet.Front.Tests;

/// <summary>Navigation de drill-down (P8-T06) : fil d'Ariane, filtre d'entité dans l'URL et retour arrière.</summary>
[Trait("Category", "Reporting")]
public sealed class ReportingDrillDownTests : BunitContext
{
    private sealed class Simule(Func<HttpRequestMessage, Task<HttpResponseMessage>> f) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct) => f(r);
    }

    private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);
    private static readonly DateOnly J = new(2026, 3, 4);
    private static readonly Guid Dir = Guid.NewGuid();
    private static readonly Guid Div = Guid.NewGuid();
    private readonly List<string> _requetes = [];
    private HttpStatusCode _statut = HttpStatusCode.OK;

    public ReportingDrillDownTests()
    {
        CultureInfo.CurrentUICulture = CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-MA");
        Services.AddLocalization();
        Services.AddLogging();
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton<ChargementService>();
        Services.AddSingleton<NotificationUiService>();
        Services.AddSingleton<GestionnaireErreursUi>();
        Services.AddSingleton(new ReportingApiClient(new HttpClient(new Simule(Repondre)) { BaseAddress = new Uri("http://localhost/") }));
        Services.AddSingleton<ReportingService>();
    }

    // Sans filtre : la direction et ses divisions ; avec ?entite=<division> : ses services, un niveau de plus au fil d'Ariane.
    private Task<HttpResponseMessage> Repondre(HttpRequestMessage r)
    {
        _requetes.Add(r.RequestUri!.PathAndQuery);
        if (_statut != HttpStatusCode.OK)
        {
            return Task.FromResult(new HttpResponseMessage(_statut));
        }

        var filtre = r.RequestUri.Query.Contains("entite=" + Div);
        var dto = new TableauDeBordDirecteurDto(J, 3,
            new Dictionary<StatutDeProjet, int> { [StatutDeProjet.EnCours] = 3 }, new Dictionary<MeteoProjet, int> { [MeteoProjet.Vert] = 3 },
            [filtre ? new(Guid.NewGuid(), "Service Un", 2, 0, 50m, 16m, 8m, 8m, -8m) : new(Div, "Division Un", 2, 0, 50m, 16m, 8m, 8m, -8m)],
            [], [], [], [], [],
            filtre ? [new(Dir, "Direction"), new(Div, "Division Un")] : [new(Dir, "Direction")]);
        return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(dto, options: Web) });
    }

    private IRenderedComponent<TableauDeBordDirecteur> Rendre(string? query = null)
    {
        Services.GetRequiredService<NavigationManager>().NavigateTo("/portefeuille" + query);
        var cut = Render<TableauDeBordDirecteur>();
        Attendre(cut);
        return cut;
    }

    private static void Attendre(IRenderedComponent<TableauDeBordDirecteur> cut) =>
        cut.WaitForState(() => cut.FindAll("[data-etat=chargement]").Count == 0 && cut.FindAll("[role=status]").Count == 0, TimeSpan.FromSeconds(5));

    [Fact]
    public void Sans_filtre_le_fil_ne_porte_que_la_direction_au_niveau_courant()
    {
        var cut = Rendre();

        _requetes.Should().Equal("/api/reporting/directeur");
        var fil = cut.Find("nav.fil-ariane");
        fil.GetAttribute("aria-label").Should().Be("Fil d'Ariane");
        fil.QuerySelectorAll(".crumb").Should().ContainSingle().Which.TextContent.Should().Be("Direction");
        fil.QuerySelector("[aria-current=page]")!.TextContent.Should().Be("Direction");
    }

    [Fact]
    public void Cliquer_sur_une_division_filtre_le_tableau_ajoute_un_niveau_et_met_le_filtre_dans_l_url()
    {
        var cut = Rendre();

        cut.Find("tr[data-division='Division Un'] button").Click();
        Attendre(cut);

        Services.GetRequiredService<NavigationManager>().Uri.Should().EndWith("/portefeuille?entite=" + Div);
        _requetes.Should().Equal("/api/reporting/directeur", "/api/reporting/directeur?entite=" + Div);
        var niveaux = cut.FindAll(".fil-ariane .crumb");
        niveaux.Select(n => n.TextContent).Should().Equal("Direction", "Division Un");
        niveaux[0].GetAttribute("href").Should().EndWith("/portefeuille", "le premier niveau retire le filtre");
        niveaux[1].GetAttribute("aria-current").Should().Be("page");
        cut.FindAll("tr[data-division='Service Un']").Should().HaveCount(1);
    }

    [Fact]
    public void Une_url_avec_filtre_est_restituee_et_le_retour_arriere_recharge_la_direction()
    {
        var cut = Rendre("?entite=" + Div);

        _requetes.Should().Equal("/api/reporting/directeur?entite=" + Div);
        cut.FindAll(".fil-ariane .crumb").Select(n => n.TextContent).Should().Equal("Direction", "Division Un");

        // Retour arrière = navigation vers l'URL sans filtre (premier niveau du fil).
        Services.GetRequiredService<NavigationManager>().NavigateTo("/portefeuille");
        Attendre(cut);

        _requetes.Last().Should().Be("/api/reporting/directeur");
        cut.FindAll(".fil-ariane .crumb").Select(n => n.TextContent).Should().Equal("Direction");
    }

    [Fact]
    public void Quitter_la_page_ne_recharge_pas_le_tableau()
    {
        var cut = Rendre("?entite=" + Div);

        Services.GetRequiredService<NavigationManager>().NavigateTo("/autre");

        _requetes.Should().HaveCount(1);
        cut.Should().NotBeNull();
    }

    [Fact]
    public void Une_entite_hors_perimetre_affiche_le_refus_sans_fil()
    {
        _statut = HttpStatusCode.Forbidden;

        var cut = Rendre("?entite=" + Guid.NewGuid());

        cut.Find("[role=alert]").Should().NotBeNull();
        cut.FindAll(".fil-ariane").Should().BeEmpty();
    }

    [Fact]
    public void En_erreur_le_tableau_propose_de_reessayer_avec_le_meme_filtre()
    {
        _statut = HttpStatusCode.InternalServerError;
        var cut = Rendre("?entite=" + Div);
        _statut = HttpStatusCode.OK;

        cut.Find("[data-etat=erreur] button").Click();
        Attendre(cut);

        _requetes.Should().Equal("/api/reporting/directeur?entite=" + Div, "/api/reporting/directeur?entite=" + Div);
        cut.FindAll(".fil-ariane .crumb").Should().HaveCount(2);
    }
}
