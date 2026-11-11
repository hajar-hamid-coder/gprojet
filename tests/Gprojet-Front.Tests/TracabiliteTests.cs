using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Bunit;
using FluentAssertions;
using Gprojet.Backend.Contracts.Exigences;
using Gprojet.Backend.Contracts.Projets;
using Gprojet.Front.Api;
using Gprojet.Front.Pages.Exigences;
using Gprojet.Front.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Gprojet.Front.Tests;

/// <summary>Matrice de traçabilité (P14-T06) : états, colonnes (non disponibles en texte), couverture, trous filtrables, export CSV.</summary>
[Trait("Category", "Exigences")]
public sealed class TracabiliteTests : BunitContext
{
    private sealed class Simule(Func<HttpRequestMessage, Task<HttpResponseMessage>> f) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct) => f(r);
    }

    private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);
    private static readonly Guid ProjetId = Guid.NewGuid();
    private static readonly Guid Exg1 = Guid.NewGuid();
    private static readonly Guid Exg2 = Guid.NewGuid();
    private static readonly Guid Ecr3 = Guid.NewGuid();

    private readonly List<string> _requetes = [];
    private bool _enErreur;
    private TaskCompletionSource? _bloquer;
    private MatriceTracabiliteDto _matrice = Matrice();
    private TrousTracabiliteDto _trous = Trous();

    public TracabiliteTests()
    {
        CultureInfo.CurrentUICulture = CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-MA");
        Services.AddLocalization();
        Services.AddLogging();
        JSInterop.Mode = JSRuntimeMode.Strict;
        JSInterop.SetupVoid("gpTelecharger", _ => true);
        Services.AddSingleton<ChargementService>();
        Services.AddSingleton<NotificationUiService>();
        Services.AddSingleton<GestionnaireErreursUi>();
        Services.AddSingleton(new ProjetsApiClient(Client()));
        Services.AddSingleton(new ExigencesApiClient(Client()));
        Services.AddSingleton<ProjetsService>();
        Services.AddSingleton<ExigencesService>();
    }

    private static CouvertureColonneDto[] Colonnes() =>
    [
        new(ColonneTracabilite.CasUtilisation, false, 0, 0), new(ColonneTracabilite.Ecran, true, 2, 1), new(ColonneTracabilite.Entite, true, 2, 2),
        new(ColonneTracabilite.Ticket, true, 2, 2), new(ColonneTracabilite.Test, false, 0, 0), new(ColonneTracabilite.MergeRequest, true, 2, 1),
        new(ColonneTracabilite.RegleGestion, true, 2, 0),
    ];

    private static MatriceTracabiliteDto Matrice(bool vide = false) => new(ProjetId, vide ? [] :
    [
        new(Exg1, 1, "Saisir un dossier", TypeDeExigence.Fonctionnelle, StatutDeExigence.Validee, StatutDeCouverture.Couverte,
            [new("ECR-001", "Liste", Guid.NewGuid())], [new("dossier", "Dossier", Guid.NewGuid())], [new("T-1", "Ticket", Guid.NewGuid())],
            [new("grp/app!12", "Merge request !12", null)], []),
        new(Exg2, 2, "Consulter", TypeDeExigence.Fonctionnelle, StatutDeExigence.AValider, StatutDeCouverture.Incomplete,
            [], [new("dossier", "Dossier", Guid.NewGuid())], [new("T-2", "Ticket", Guid.NewGuid())], [], []),
    ], Colonnes(), vide ? 0 : 2);

    private static TrousTracabiliteDto Trous(bool vide = false)
    {
        TrouTracabiliteDto[] trous = vide ? [] :
        [
            new(TypeDeTrouTracabilite.ExigenceSansEcran, Exg2, "EXG-002", "Consulter"),
            new(TypeDeTrouTracabilite.EcranSansExigence, Ecr3, "ECR-003", "Orphelin"),
        ];
        return new TrousTracabiliteDto(trous,
            [.. Enum.GetValues<TypeDeTrouTracabilite>().Select(t => new TotalTrousDto(t, trous.Count(x => x.Type == t), t != TypeDeTrouTracabilite.ExigenceSansTest))],
            trous.Length);
    }

    private HttpClient Client() => new(new Simule(RepondreAsync)) { BaseAddress = new Uri("http://localhost/") };

    private static HttpResponseMessage Json<T>(T v) => new(HttpStatusCode.OK) { Content = JsonContent.Create(v, options: Web) };

    private async Task<HttpResponseMessage> RepondreAsync(HttpRequestMessage r)
    {
        _requetes.Add(r.RequestUri!.PathAndQuery);
        var chemin = r.RequestUri.AbsolutePath;
        var racine = $"/api/projets/{ProjetId}";
        if (chemin == racine)
        {
            return Json(new ProjetDto(ProjetId, "PRJ", "Portail", null, null, null, Guid.NewGuid(), PrioriteProjet.Normale, StatutDeProjet.EnCours,
                ClassificationProjet.Interne, Guid.NewGuid(), Guid.NewGuid(), null, null, null, null, [], 1));
        }

        if (_bloquer is not null)
        {
            await _bloquer.Task;
        }

        return chemin switch
        {
            _ when _enErreur => new HttpResponseMessage(HttpStatusCode.InternalServerError),
            var c when c == $"{racine}/exigences/tracabilite" => Json(_matrice),
            var c when c == $"{racine}/exigences/tracabilite/trous" => Json(_trous),
            var c when c == $"{racine}/exigences/tracabilite/export" => new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent([0xEF, 0xBB, 0xBF, 0x41]) },
            _ => new HttpResponseMessage(HttpStatusCode.NotFound),
        };
    }

    private IRenderedComponent<TracabiliteProjet> Rendre() => Render<TracabiliteProjet>(p => p.Add(c => c.ProjetId, ProjetId));

    [Fact]
    public void Pendant_le_chargement_un_statut_est_annonce()
    {
        _bloquer = new TaskCompletionSource();
        var cut = Rendre();

        cut.WaitForAssertion(() => cut.Find("[role=status]").TextContent.Should().Contain("Chargement"));
        _bloquer.SetResult();
        cut.WaitForAssertion(() => cut.Find("#trc-matrice").Should().NotBeNull());
    }

    [Fact]
    public void La_matrice_affiche_les_colonnes_la_couverture_en_texte_et_les_maillons_non_disponibles()
    {
        var cut = Rendre();

        cut.WaitForAssertion(() => cut.Find("#trc-matrice").Should().NotBeNull());
        cut.Find("#trc-matrice caption").TextContent.Should().NotBeNullOrWhiteSpace();
        cut.FindAll("#trc-matrice thead th[scope=col]").Select(th => th.TextContent).Should().Equal(
            "Exigence", "Couverture", "Cas d'utilisation", "Écrans", "Entités", "Tickets", "Tests", "Merge requests", "Règles de gestion");
        cut.FindAll("#trc-matrice tbody tr").Should().HaveCount(2);
        var badge = cut.Find($"tr#trc-{Exg2} .status-badge");
        badge.TextContent.Should().Contain("Incomplète");
        badge.QuerySelector("i")!.GetAttribute("aria-hidden").Should().Be("true");
        cut.Find($"tr#trc-{Exg1} .status-badge").TextContent.Should().Contain("Couverte");
        cut.Find($"tr#trc-{Exg1}").TextContent.Should().Contain("ECR-001").And.Contain("grp/app!12").And.Contain("Non disponible");
        cut.Find($"tr#trc-{Exg1} th a").GetAttribute("href").Should().Be($"projets/{ProjetId}/exigences/{Exg1}");

        cut.Find("#trc-col-Ecran .stat-value").TextContent.Should().Be("1 / 2");
        cut.Find("#trc-col-Ecran .stat-bar").GetAttribute("aria-label").Should().Contain("50");
        cut.Find("#trc-col-Test").TextContent.Should().Contain("Non disponible");
        cut.FindAll("#trc-col-Test .stat-bar").Should().BeEmpty();
    }

    [Fact]
    public void Les_trous_sont_listes_et_filtrables_par_type_sans_le_type_desactive()
    {
        var cut = Rendre();
        cut.WaitForAssertion(() => cut.FindAll("#trc-liste-trous li").Should().HaveCount(2));
        cut.Find("#trc-trous-titre").TextContent.Should().Contain("(2)");
        cut.FindAll("#trc-filtre option").Select(o => o.GetAttribute("value")).Should().NotContain(nameof(TypeDeTrouTracabilite.ExigenceSansTest));
        cut.Find("#trc-liste-trous").TextContent.Should().Contain("Écran sans exigence").And.Contain("ECR-003");

        cut.Find("#trc-filtre").Change(nameof(TypeDeTrouTracabilite.EcranSansExigence));

        cut.FindAll("#trc-liste-trous li").Should().ContainSingle().Which.QuerySelector("a")!.GetAttribute("href")
            .Should().Be($"projets/{ProjetId}/conception/ecrans/{Ecr3}");
    }

    [Fact]
    public void Matrice_vide_et_sans_trou_affiche_les_etats_vides()
    {
        (_matrice, _trous) = (Matrice(vide: true), Trous(vide: true));
        var cut = Rendre();

        cut.WaitForAssertion(() => cut.FindAll(".empty-state[role=status]").Should().HaveCount(2));
        cut.Markup.Should().Contain("Aucun trou de traçabilité").And.Contain("Aucune exigence courante");
        cut.FindAll("#trc-matrice").Should().BeEmpty();
    }

    [Fact]
    public void Une_erreur_propose_de_reessayer()
    {
        _enErreur = true;
        var cut = Rendre();
        cut.WaitForAssertion(() => cut.Find(".empty-state[role=alert]").Should().NotBeNull());

        _enErreur = false;
        cut.Find(".empty-state button").Click();

        cut.WaitForAssertion(() => cut.Find("#trc-matrice").Should().NotBeNull());
    }

    [Fact]
    public void Le_bouton_export_telecharge_le_csv()
    {
        var cut = Rendre();
        cut.WaitForAssertion(() => cut.Find("#trc-export"));

        cut.Find("#trc-export").Click();

        cut.WaitForAssertion(() => JSInterop.Invocations.Should().ContainSingle(i => i.Identifier == "gpTelecharger"));
        _requetes.Should().Contain($"/api/projets/{ProjetId}/exigences/tracabilite/export?format=csv");
        var appel = JSInterop.Invocations["gpTelecharger"].Single();
        appel.Arguments[0].Should().Be("tracabilite-PRJ.csv");
        appel.Arguments[1].Should().Be("text/csv");
    }
}
