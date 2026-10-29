using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Bunit;
using FluentAssertions;
using Gprojet.Backend.Contracts.Planification;
using Gprojet.Backend.Contracts.Projets;
using Gprojet.Front.Api;
using Gprojet.Front.Components;
using Gprojet.Front.Models.Planification;
using Gprojet.Front.Pages.Planification;
using Gprojet.Front.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Gprojet.Front.Tests;

/// <summary>Gantt (Frappe Gantt) et réseau PERT (Cytoscape.js) de la planification (P6-T11, H-005) : données transmises au module JS, déplacement → PUT → planning relu.</summary>
[Trait("Category", "Planification")]
public sealed class GanttPertTests : BunitContext
{
    private sealed class Simule(Func<HttpRequestMessage, string?, HttpResponseMessage> f) : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct) =>
            f(r, r.Content is null ? null : await r.Content.ReadAsStringAsync(ct));
    }

    private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);
    private static readonly Guid ProjetId = Guid.NewGuid();
    private static readonly Guid PhaseId = Guid.NewGuid();
    private static readonly Guid A = Guid.NewGuid();
    private static readonly Guid B = Guid.NewGuid();
    private static readonly Guid C = Guid.NewGuid();
    private static readonly Guid D = Guid.NewGuid();

    private readonly List<(HttpMethod Methode, string Url, string? Corps)> _requetes = [];
    private HttpStatusCode _statutPut = HttpStatusCode.OK;
    private bool _recalcule;

    public GanttPertTests()
    {
        CultureInfo.CurrentUICulture = CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-MA");
        Services.AddLocalization();
        Services.AddLogging();
        JSInterop.Mode = JSRuntimeMode.Strict;
        JSInterop.SetupVoid("gpPlanification.gantt", _ => true);
        JSInterop.SetupVoid("gpPlanification.pert", _ => true);
        JSInterop.SetupVoid("gpPlanification.liberer", _ => true);
        Services.AddSingleton<ChargementService>();
        Services.AddSingleton<NotificationUiService>();
        Services.AddSingleton<GestionnaireErreursUi>();
        HttpClient Client() => new(new Simule(Repondre)) { BaseAddress = new Uri("http://localhost/") };
        Services.AddSingleton(new PlanificationApiClient(Client()));
        Services.AddSingleton(new ProjetsApiClient(Client()));
        Services.AddSingleton<PlanificationService>();
        Services.AddSingleton<ProjetsService>();
    }

    private static TacheDto Tache(Guid id, string wbs, string titre, decimal? charge, DateOnly? debut, DateOnly? fin, bool critique, uint version = 3) =>
        new(id, ProjetId, PhaseId, wbs, titre, null, 1, ModeDExecution.Sequentielle, PrioriteProjet.Normale, Guid.NewGuid(), null, debut, fin,
            null, charge, null, null, 25m, critique, false, null, version);

    private static DateOnly J(int jour) => new(2026, 11, jour);

    // A 1.1 critique ; B 1.2 jalon critique ; C 1.10 (marge 2 j) ; D 1.3 sans date (hors Gantt). A → B (FD), A → C (FD + 2 j).
    private List<TacheDto> Taches() =>
    [
        Tache(C, "1.10", "Recette", 8m, _recalcule ? J(6) : J(4), _recalcule ? J(6) : J(4), false, _recalcule ? 4u : 3u),
        Tache(A, "1.1", "Analyse", 16m, J(2), J(3), true),
        Tache(D, "1.3", "Documentation", 8m, null, null, false),
        Tache(B, "1.2", "Livraison", 0m, J(4), J(4), true),
    ];

    private static HttpResponseMessage Json<T>(T valeur) => new(HttpStatusCode.OK) { Content = JsonContent.Create(valeur, options: Web) };

    private HttpResponseMessage Repondre(HttpRequestMessage r, string? corps)
    {
        _requetes.Add((r.Method, r.RequestUri!.AbsolutePath, corps));
        var chemin = r.RequestUri.AbsolutePath;
        if (r.Method == HttpMethod.Put && chemin == $"/api/projets/{ProjetId}/taches/{C}")
        {
            if (_statutPut != HttpStatusCode.OK)
            {
                return new HttpResponseMessage(_statutPut) { Content = JsonContent.Create(new { title = "Conflit", status = 409, detail = "Modifiée entre-temps." }) };
            }

            _recalcule = true; // le serveur a recalculé le chemin critique dans la même transaction
            return Json(Taches().Single(t => t.Id == C));
        }

        return chemin switch
        {
            _ when chemin == $"/api/projets/{ProjetId}" => Json(new ProjetDto(ProjetId, "PRJ", "Portail", null, null, null, Guid.NewGuid(), PrioriteProjet.Normale,
                StatutDeProjet.EnCours, ClassificationProjet.Interne, Guid.NewGuid(), Guid.NewGuid(), null, null, null, null, [], 1)),
            _ when chemin.EndsWith("/taches", StringComparison.Ordinal) => Json(Taches()),
            _ when chemin.EndsWith("/planning", StringComparison.Ordinal) => Json(Taches().Select(t =>
                new PlanningTacheDto(t.Id, ProjetId, PhaseId, t.CodeWbs, t.Titre, t.DateDebutPrevue, t.DateFinPrevue, t.EstCritique ? 0m : 2m, t.EstCritique ? 0m : 2m, t.EstCritique)).ToList()),
            _ when chemin.EndsWith("/dependances", StringComparison.Ordinal) => Json(new[]
            {
                new DependanceDto(Guid.NewGuid(), A, B, TypeDeLien.FinDebut, 0m, 1),
                new DependanceDto(Guid.NewGuid(), A, C, TypeDeLien.FinDebut, 2m, 1),
            }),
            _ when chemin == "/api/planification/workflows" => Json(Array.Empty<WorkflowDto>()),
            _ when chemin.EndsWith("/phases", StringComparison.Ordinal) => Json(Array.Empty<PhaseDto>()),
            _ when chemin.EndsWith("/tickets", StringComparison.Ordinal) => Json(Array.Empty<TicketDto>()),
            _ when chemin.EndsWith("/transitions-autorisees", StringComparison.Ordinal) => Json(Array.Empty<TransitionAutoriseeDto>()),
            _ => new HttpResponseMessage(HttpStatusCode.NotFound),
        };
    }

    private IRenderedComponent<PlanificationProjet> RendreOnglet(int index)
    {
        var cut = Render<PlanificationProjet>(p => p.Add(c => c.ProjetId, ProjetId));
        cut.WaitForState(() => cut.FindAll("[role=tab]").Count == 4);
        cut.FindAll("[role=tab]")[index].Click();
        return cut;
    }

    private IReadOnlyList<BarreGantt> DernieresBarres() => (IReadOnlyList<BarreGantt>)JSInterop.Invocations["gpPlanification.gantt"][^1].Arguments[1]!;

    [Fact]
    public void L_enveloppe_gantt_transmet_les_taches_datees_dans_l_ordre_wbs_avec_dependances_jalons_et_chemin_critique()
    {
        var cut = RendreOnglet(2);
        cut.WaitForAssertion(() => JSInterop.VerifyInvoke("gpPlanification.gantt"));

        var barres = DernieresBarres();
        barres.Select(b => b.Name).Should().Equal("1.1 Analyse", "1.2 Livraison", "1.10 Recette");
        barres.Should().NotContain(b => b.Id == D.ToString(), "une tâche sans dates n'est pas dessinée");
        barres[0].Should().Be(new BarreGantt(A.ToString(), "1.1 Analyse", "2026-11-02", "2026-11-03", 25m, "", "gp-critique"));
        barres[1].CustomClass.Should().Be("gp-jalon-critique");
        barres[2].Dependencies.Should().Be(A.ToString());
        barres[2].CustomClass.Should().BeNull();

        var invocation = JSInterop.Invocations["gpPlanification.gantt"][^1];
        JsonSerializer.Serialize(invocation.Arguments[2], Web).Should().Be("""{"vue":"Day","langue":"fr"}""");
        invocation.Arguments[3].Should().NotBeNull("référence .NET pour le rappel de fin de glisser");
        JsonSerializer.Serialize(barres[0], Web).Should().Contain("\"custom_class\":\"gp-critique\"").And.Contain("\"start\":\"2026-11-02\"");

        cut.Find(".gp-gantt").GetAttribute("role").Should().Be("img");
        cut.Find(".gp-gantt").GetAttribute("aria-label").Should().Contain("3");
        cut.FindAll("table.tableau-planning tbody tr").Select(r => r.GetAttribute("data-tache")).Should().Equal("1.1", "1.2", "1.3", "1.10");
    }

    [Fact]
    public void Changer_d_echelle_redessine_le_gantt_avec_la_vue_demandee()
    {
        var cut = RendreOnglet(2);
        cut.WaitForAssertion(() => JSInterop.VerifyInvoke("gpPlanification.gantt"));

        cut.FindAll(".groupe-boutons button")[1].Click();

        cut.WaitForAssertion(() => JSInterop.VerifyInvoke("gpPlanification.gantt", 2));
        JsonSerializer.Serialize(JSInterop.Invocations["gpPlanification.gantt"][^1].Arguments[2], Web).Should().Contain("\"vue\":\"Week\"");
        cut.FindAll(".groupe-boutons button")[1].GetAttribute("aria-pressed").Should().Be("true");
    }

    [Fact]
    public async Task Deplacer_une_barre_envoie_le_put_de_la_tache_puis_redessine_le_planning_recalcule()
    {
        var cut = RendreOnglet(2);
        cut.WaitForAssertion(() => JSInterop.VerifyInvoke("gpPlanification.gantt"));
        _requetes.Clear();

        await cut.InvokeAsync(() => cut.FindComponent<DiagrammeGantt>().Instance.SurDeplacementAsync(C.ToString(), "2026-11-09", "2026-11-10"));

        var put = _requetes.Should().ContainSingle(r => r.Methode == HttpMethod.Put).Which;
        put.Url.Should().Be($"/api/projets/{ProjetId}/taches/{C}");
        var saisie = JsonSerializer.Deserialize<SaisieTacheDto>(put.Corps!, Web)!;
        saisie.Should().Be(new SaisieTacheDto("Recette", ModeExecution: ModeDExecution.Sequentielle, DateDebutPrevue: J(9), DateFinPrevue: J(10), ChargeEstimeeH: 8m, Version: 3));
        _requetes.SkipWhile(r => r.Methode != HttpMethod.Put).Select(r => r.Url).Should().Contain($"/api/projets/{ProjetId}/planning", "le planning recalculé est relu");

        cut.WaitForAssertion(() => JSInterop.VerifyInvoke("gpPlanification.gantt", 2));
        DernieresBarres().Single(b => b.Id == C.ToString()).Start.Should().Be("2026-11-06", "la barre reprend la date retenue par le chemin critique");
        Services.GetRequiredService<NotificationUiService>().Messages.Should().ContainSingle(m => m.Type == TypeNotification.Info)
            .Which.Message.Should().Contain("1.10").And.Contain("06/11/2026");
    }

    [Fact]
    public async Task Un_conflit_de_version_est_notifie_et_le_gantt_revient_a_l_etat_du_serveur()
    {
        _statutPut = HttpStatusCode.Conflict;
        var cut = RendreOnglet(2);
        cut.WaitForAssertion(() => JSInterop.VerifyInvoke("gpPlanification.gantt"));

        await cut.InvokeAsync(() => cut.FindComponent<DiagrammeGantt>().Instance.SurDeplacementAsync(C.ToString(), "2026-11-09", "2026-11-10"));

        Services.GetRequiredService<NotificationUiService>().Messages.Should().ContainSingle(m => m.Type == TypeNotification.Erreur);
        cut.WaitForAssertion(() => JSInterop.VerifyInvoke("gpPlanification.gantt", 2));
        DernieresBarres().Single(b => b.Id == C.ToString()).Start.Should().Be("2026-11-04", "la barre revient à sa position enregistrée");
    }

    [Fact]
    public void Le_tableau_permet_le_deplacement_au_clavier_et_refuse_une_fin_avant_le_debut()
    {
        var cut = RendreOnglet(2);
        cut.WaitForAssertion(() => JSInterop.VerifyInvoke("gpPlanification.gantt"));
        _requetes.Clear();
        AngleSharp.Dom.IElement Ligne() => cut.Find("tr[data-tache='1.10']");

        Ligne().QuerySelector("button")!.HasAttribute("disabled").Should().BeTrue("rien n'a changé");
        cut.Find("tr[data-tache='1.10'] input[aria-label='Fin prévue de Recette']").Change("2026-11-01");
        Ligne().QuerySelector("[role=alert]")!.TextContent.Should().Contain("La fin doit suivre le début");
        Ligne().QuerySelector("button")!.HasAttribute("disabled").Should().BeTrue();

        cut.Find("tr[data-tache='1.10'] input[aria-label='Début prévu de Recette']").Change("2026-11-09");
        cut.Find("tr[data-tache='1.10'] input[aria-label='Fin prévue de Recette']").Change("2026-11-10");
        cut.Find("tr[data-tache='1.10'] button").Click();

        cut.WaitForAssertion(() => _requetes.Should().ContainSingle(r => r.Methode == HttpMethod.Put));
        _requetes.Single(r => r.Methode == HttpMethod.Put).Corps.Should().Contain("\"dateDebutPrevue\":\"2026-11-09\"").And.Contain("\"dateFinPrevue\":\"2026-11-10\"");
        cut.WaitForAssertion(() => cut.Find("tr[data-tache='1.10'] input[aria-label='Début prévu de Recette']").GetAttribute("value").Should().Be("2026-11-06"));
    }

    [Fact]
    public void L_enveloppe_pert_transmet_noeuds_et_liens_avec_criticite_et_le_tableau_est_en_lecture_seule()
    {
        var cut = RendreOnglet(3);
        cut.WaitForAssertion(() => JSInterop.VerifyInvoke("gpPlanification.pert"));

        var invocation = JSInterop.Invocations["gpPlanification.pert"][^1];
        var noeuds = (IReadOnlyList<NoeudPert>)invocation.Arguments[1]!;
        var liens = (IReadOnlyList<LienPert>)invocation.Arguments[2]!;
        noeuds.Should().HaveCount(4);
        noeuds.Single(n => n.Id == B.ToString()).Should().Match<NoeudPert>(n => n.Critique && n.Jalon);
        noeuds.Single(n => n.Id == C.ToString()).Libelle.Should().Contain("1.10 Recette").And.Contain("Marge : 2 j");
        liens.Should().BeEquivalentTo(new[]
        {
            new { Source = A.ToString(), Cible = B.ToString(), Libelle = "FD", Critique = true },
            new { Source = A.ToString(), Cible = C.ToString(), Libelle = "FD+2", Critique = false },
        });
        JSInterop.Invocations.Should().NotContain(i => i.Identifier == "gpPlanification.gantt");
        cut.FindAll("table.tableau-planning input").Should().BeEmpty();
        cut.Find("tr[data-tache='1.10']").TextContent.Should().Contain("1.1 (FD)").And.Contain("2 j");
    }

    [Fact]
    public void La_saisie_reconstruite_garde_l_estimation_a_trois_points()
    {
        var t = Tache(C, "1.1", "X", 6m, null, null, false) with { ChargeOptimisteH = 4m, ChargePessimisteH = 10m };

        var s = PlanificationService.Saisie(t, J(2), J(3));

        s.ChargeProbableH.Should().Be(5.5m, "(4 + 4 × 5,5 + 10) / 6 = 6");
        (s.ChargeOptimisteH, s.ChargePessimisteH, s.DateDebutPrevue, s.DateFinPrevue, s.Version).Should().Be((4m, 10m, J(2), J(3), 3u));
        new SaisieTacheDtoValidator().Validate(s).IsValid.Should().BeTrue();
    }
}
