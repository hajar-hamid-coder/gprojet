using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Bunit;
using FluentAssertions;
using Gprojet.Backend.Contracts.Projets;
using Gprojet.Backend.Contracts.Qualite;
using Gprojet.Front.Api;
using Gprojet.Front.Pages.Qualite;
using Gprojet.Front.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Gprojet.Front.Tests;

/// <summary>Cahier de recette (P15-T02) : couverture affichée, plans, génération du cahier, état d'erreur.</summary>
[Trait("Category", "Recette")]
public sealed class RecetteTests : BunitContext
{
    private sealed class Simule(Func<HttpRequestMessage, HttpResponseMessage> f) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct) => Task.FromResult(f(r));
    }

    private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);
    private static readonly Guid ProjetId = Guid.NewGuid();
    private static readonly Guid PlanId = Guid.NewGuid();

    private readonly List<string> _requetes = [];
    private bool _enErreur;

    public RecetteTests()
    {
        CultureInfo.CurrentUICulture = CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-MA");
        Services.AddLocalization();
        Services.AddLogging();
        Services.AddSingleton<ChargementService>();
        Services.AddSingleton<NotificationUiService>();
        Services.AddSingleton<GestionnaireErreursUi>();
        Services.AddSingleton(new ProjetsApiClient(Client()));
        Services.AddSingleton(new RecetteApiClient(Client()));
        Services.AddSingleton(new PlanificationApiClient(Client()));
        Services.AddSingleton<ProjetsService>();
        Services.AddSingleton<RecetteService>();
    }

    private HttpClient Client() => new(new Simule(Repondre)) { BaseAddress = new Uri("http://localhost/") };

    private static HttpResponseMessage Json<T>(T v) => new(HttpStatusCode.OK) { Content = JsonContent.Create(v, options: Web) };

    private HttpResponseMessage Repondre(HttpRequestMessage r)
    {
        _requetes.Add($"{r.Method} {r.RequestUri!.AbsolutePath}");
        var racine = $"/api/projets/{ProjetId}";
        var chemin = r.RequestUri.AbsolutePath;
        if (chemin == racine)
        {
            return Json(new ProjetDto(ProjetId, "PRJ", "Portail", null, null, null, Guid.NewGuid(), PrioriteProjet.Normale, StatutDeProjet.EnCours,
                ClassificationProjet.Interne, Guid.NewGuid(), Guid.NewGuid(), null, null, null, null, [], 1, PeutEcrireSuivi: true));
        }

        if (_enErreur)
        {
            return new HttpResponseMessage(HttpStatusCode.InternalServerError);
        }

        return chemin switch
        {
            var c when c == $"{racine}/recette/plans" => Json(new[] { new PlanTestDto(PlanId, ProjetId, 1, "Recette V1", null, "1.0", StatutDePlanTest.Brouillon, 2) }),
            var c when c == $"{racine}/recette/campagnes" => Json(Array.Empty<CampagneTestDto>()),
            var c when c == $"{racine}/recette/couverture" => Json(new CouvertureExigencesDto(3, 2, 1, 1, 66.7m,
            [
                new(Guid.NewGuid(), 1, "Saisir", 2, StatutDeCouvertureTest.EnEchec),
                new(Guid.NewGuid(), 2, "Consulter", 1, StatutDeCouvertureTest.Passee),
                new(Guid.NewGuid(), 3, "Archiver", 0, StatutDeCouvertureTest.NonCouverte),
            ])),
            var c when c == $"{racine}/recette/plans/{PlanId}/generer" => Json(new GenerationCahierDto(2, 0)),
            _ => new HttpResponseMessage(HttpStatusCode.NotFound),
        };
    }

    [Fact]
    public void Affiche_la_couverture_les_plans_et_le_statut_de_chaque_exigence()
    {
        var page = Render<RecetteProjet>(p => p.Add(x => x.ProjetId, ProjetId));
        page.WaitForAssertion(() => page.Find("#rec-couverture").TextContent.Should().Contain("2 / 3").And.Contain("66,7"));
        page.Find("#rec-plans").TextContent.Should().Contain("PT-001").And.Contain("Recette V1");
        page.FindAll("#rec-exigences tbody tr").Should().HaveCount(3);
        page.Find("#rec-exigences").TextContent.Should().Contain("EXG-003").And.Contain("Non couverte");
    }

    [Fact]
    public void La_generation_appelle_le_serveur_puis_recharge()
    {
        var page = Render<RecetteProjet>(p => p.Add(x => x.ProjetId, ProjetId));
        page.WaitForAssertion(() => page.Find("#rec-plans"));
        page.FindAll("#rec-plans button").First(b => b.TextContent.Contains("Générer")).Click();
        page.WaitForAssertion(() => _requetes.Should().Contain($"POST /api/projets/{ProjetId}/recette/plans/{PlanId}/generer"));
    }

    [Fact]
    public void Une_erreur_serveur_affiche_un_etat_d_erreur_avec_reessayer()
    {
        _enErreur = true;
        var page = Render<RecetteProjet>(p => p.Add(x => x.ProjetId, ProjetId));
        page.WaitForAssertion(() => page.Find("[role=alert]").TextContent.Should().Contain("Impossible de charger"));
    }
}
