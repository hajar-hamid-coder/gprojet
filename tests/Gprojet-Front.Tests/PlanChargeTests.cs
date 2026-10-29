using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Bunit;
using FluentAssertions;
using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Contracts.Organisation;
using Gprojet.Backend.Contracts.Temps;
using Gprojet.Front.Api;
using Gprojet.Front.Pages.Temps;
using Gprojet.Front.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Gprojet.Front.Tests;

/// <summary>Carte de chaleur du plan de charge (P7-T08, H-126).</summary>
[Trait("Category", "Temps")]
public sealed class PlanChargeTests : BunitContext
{
    private sealed class Simule(Func<HttpRequestMessage, HttpResponseMessage> f) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct) => Task.FromResult(f(r));
    }

    private sealed class HorlogeFixe(DateTimeOffset maintenant) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => maintenant;
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }

    private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);
    private static readonly DateOnly Lundi = new(2026, 3, 2); // horloge fixée au mercredi 4 mars 2026
    private static readonly Guid Alice = Guid.NewGuid();
    private static readonly Guid Bob = Guid.NewGuid();
    private static readonly Guid Carl = Guid.NewGuid();
    private static readonly Guid Comp = Guid.NewGuid();
    private static readonly Guid Entite = Guid.NewGuid();

    private readonly List<string> _urls = [];
    private HttpStatusCode _plan = HttpStatusCode.OK;
    private string? _semaineEnEchec;

    public PlanChargeTests()
    {
        CultureInfo.CurrentUICulture = CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-MA");
        Services.AddLocalization();
        Services.AddLogging();
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton<TimeProvider>(new HorlogeFixe(new DateTimeOffset(2026, 3, 4, 10, 0, 0, TimeSpan.Zero)));
        Services.AddSingleton<ChargementService>();
        Services.AddSingleton<NotificationUiService>();
        Services.AddSingleton<GestionnaireErreursUi>();
        HttpClient Client() => new(new Simule(Repondre)) { BaseAddress = new Uri("http://localhost/") };
        Services.AddSingleton(new TempsApiClient(Client()));
        Services.AddSingleton(new OrganisationApiClient(Client()));
        Services.AddSingleton<OrganisationService>();
        Services.AddSingleton<PlanChargeService>();
    }

    private static LignePlanChargeDto Ligne(Guid id, string nom, decimal taux, StatutDOccupation statut) =>
        new(id, nom, NiveauDePlanCharge.Agent, 5m, 5m, 0m, taux, statut, 0);

    private static HttpResponseMessage Json<T>(T v) => new(HttpStatusCode.OK) { Content = JsonContent.Create(v, options: Web) };

    private HttpResponseMessage Repondre(HttpRequestMessage r)
    {
        var chemin = r.RequestUri!.AbsolutePath;
        var requete = r.RequestUri.Query;
        _urls.Add(chemin + requete);
        if (chemin == "/api/temps/plan-de-charge")
        {
            if (_plan != HttpStatusCode.OK)
            {
                return new HttpResponseMessage(_plan);
            }

            if (_semaineEnEchec is not null && requete.Contains($"debut={_semaineEnEchec}", StringComparison.Ordinal))
            {
                return new HttpResponseMessage(HttpStatusCode.InternalServerError);
            }

            // Première semaine : Alice 120 %, Bob 40 %, Carl 80 % ; les autres : Alice 100 % ok.
            return Json(requete.Contains("debut=2026-03-02", StringComparison.Ordinal)
                ? new[] { Ligne(Alice, "Alice", 120m, StatutDOccupation.Surcharge), Ligne(Bob, "Bob", 40m, StatutDOccupation.SousCharge), Ligne(Carl, "Carl", 80m, StatutDOccupation.Ok) }
                : [Ligne(Alice, "Alice", 100m, StatutDOccupation.Ok)]);
        }

        return chemin switch
        {
            "/api/organisation/entites" => Json(Array.Empty<EntiteOrganisationnelleDto>()
                .Append(new EntiteOrganisationnelleDto(Entite, "SRV1", "Service 1", null, NiveauOrganigramme.Service, null, null, "a", true, null, 3, 1))),
            "/api/organisation/competences" => Json(new[] { new CompetenceDto(Comp, "CS", "C#", null) }),
            "/api/organisation/agents" => Json(new PageDto<AgentDto>([Agent(Bob)], 1, 1, 200)),
            _ => new HttpResponseMessage(HttpStatusCode.NotFound),
        };
    }

    private static AgentDto Agent(Guid id) =>
        new(id, "M1", "Nom", "Prenom", "a@b.c", null, Entite, "SRV1", null, null, 35m, true, [], 1);

    private IRenderedComponent<PlanCharge> Rendre(int attendues = 3)
    {
        var cut = Render<PlanCharge>();
        cut.WaitForState(() => cut.FindAll("tbody tr").Count == attendues || cut.FindAll("[role=alert]").Count > 0);
        return cut;
    }

    [Fact]
    public void Les_cellules_portent_la_classe_de_leur_statut_et_le_taux_en_texte()
    {
        var cut = Rendre();

        var alice = cut.Find("tr[data-agent=Alice] td[data-semaine='2026-03-02']");
        alice.ClassList.Should().Contain("surcharge");
        alice.TextContent.Should().Contain("120");
        cut.Find("tr[data-agent=Bob] td[data-semaine='2026-03-02']").ClassList.Should().Contain("sous-charge");
        var carl = cut.Find("tr[data-agent=Carl] td[data-semaine='2026-03-02']");
        carl.ClassList.Should().Contain("normal").And.NotContain("surcharge");
        carl.TextContent.Should().Contain("80");
        cut.Find("caption").Should().NotBeNull();
        cut.FindAll("th[scope=col]").Should().HaveCount(9); // agent + 8 semaines
    }

    [Fact]
    public void La_fenetre_envoie_un_appel_par_semaine_du_lundi_au_dimanche()
    {
        Rendre();

        var appels = _urls.Where(u => u.StartsWith("/api/temps/plan-de-charge", StringComparison.Ordinal)).ToList();
        appels.Should().HaveCount(8);
        appels.Should().Contain("/api/temps/plan-de-charge?debut=2026-03-02&fin=2026-03-08&niveau=agent");
        appels.Should().Contain("/api/temps/plan-de-charge?debut=2026-04-20&fin=2026-04-26&niveau=agent");
    }

    [Fact]
    public void Changer_le_nombre_de_semaines_recharge_la_fenetre()
    {
        var cut = Rendre();
        _urls.Clear();

        cut.Find("#pc-semaines").Change("4");
        cut.WaitForState(() => cut.FindAll("th[scope=col]").Count == 5);

        _urls.Count(u => u.StartsWith("/api/temps/plan-de-charge", StringComparison.Ordinal)).Should().Be(4);
    }

    [Fact]
    public void Le_filtre_entite_envoie_entiteId()
    {
        var cut = Rendre();
        _urls.Clear();

        cut.Find("#pc-entite").Change(Entite.ToString());
        cut.WaitForState(() => _urls.Count(u => u.Contains($"entiteId={Entite}", StringComparison.Ordinal)) >= 8);

        _urls.Where(u => u.StartsWith("/api/temps/plan-de-charge", StringComparison.Ordinal)).Should().OnlyContain(u => u.Contains($"entiteId={Entite}", StringComparison.Ordinal));
    }

    [Fact]
    public void Le_filtre_competence_ne_garde_que_les_agents_qui_l_ont()
    {
        var cut = Rendre();

        cut.Find("#pc-competence").Change(Comp.ToString());
        cut.WaitForState(() => cut.FindAll("tbody tr").Count == 1);

        cut.FindAll("tbody tr").Single().GetAttribute("data-agent").Should().Be("Bob");
        _urls.Should().Contain(u => u.StartsWith("/api/organisation/agents", StringComparison.Ordinal) && u.Contains($"competenceId={Comp}", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(HttpStatusCode.Forbidden, "ne dirigez aucune entité")]
    [InlineData(HttpStatusCode.NotFound, "introuvable ou hors de votre périmètre")]
    public void Les_refus_sont_affiches_sans_grille(HttpStatusCode statut, string texte)
    {
        _plan = statut;

        var cut = Rendre();

        cut.Find("[role=alert]").TextContent.Should().Contain(texte);
        cut.FindAll("table").Should().BeEmpty();
    }

    [Fact]
    public void Un_echec_partiel_est_signale_sans_casser_la_grille()
    {
        _semaineEnEchec = "2026-03-09";

        var cut = Rendre();

        cut.Find(".message-avertissement").TextContent.Should().Contain("09");
        cut.Find("tr[data-agent=Alice] td[data-semaine='2026-03-02']").ClassList.Should().Contain("surcharge");
        cut.Find("tr[data-agent=Alice] td[data-semaine='2026-03-09']").ClassList.Should().Contain("vide");
    }
}
