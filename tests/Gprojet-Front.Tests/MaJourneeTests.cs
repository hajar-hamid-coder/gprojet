using System.Globalization;
using System.Net;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Bunit;
using FluentAssertions;
using Gprojet.Backend.Contracts.Planification;
using Gprojet.Backend.Contracts.Temps;
using Gprojet.Front.Api;
using Gprojet.Front.Auth;
using Gprojet.Front.Layouts;
using Gprojet.Front.Pages.Planification;
using Gprojet.Front.Services;
using Gprojet.Front.State;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.JSInterop;

namespace Gprojet.Front.Tests;

/// <summary>Favoris et pages récentes dans le menu (stockage navigateur par utilisateur) ; « Ma journée » : seules les échéances du jour et la saisie de temps.</summary>
[Trait("Category", "MaJournee")]
public sealed class MaJourneeTests : BunitContext
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private static readonly Guid AgentId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly DateOnly Aujourdhui = new(2026, 11, 30); // lundi
    private static readonly DateTimeOffset Maintenant = new(2026, 11, 30, 10, 0, 0, TimeSpan.Zero);

    private sealed class Fournisseur(ClaimsPrincipal utilisateur) : AuthenticationStateProvider
    {
        public override Task<AuthenticationState> GetAuthenticationStateAsync() => Task.FromResult(new AuthenticationState(utilisateur));
    }

    private sealed class Horloge : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => Maintenant;

        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }

    // Réponses des endpoints « moi » : tickets fournis, aucune tâche prête, feuille de temps vide.
    private sealed class ServeurFactice(IReadOnlyList<TicketDto> tickets) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct)
        {
            var chemin = r.RequestUri!.AbsolutePath;
            HttpResponseMessage reponse = chemin switch
            {
                "/api/moi/tickets" => Corps(tickets),
                "/api/moi/prochaine-tache" => new HttpResponseMessage(HttpStatusCode.NoContent),
                "/api/planification/workflows" => Corps(Array.Empty<WorkflowDto>()),
                _ when chemin.StartsWith("/api/temps/feuilles/", StringComparison.Ordinal) =>
                    Corps(new FeuilleTempsDto(null, Aujourdhui, StatutDeFeuilleTemps.Brouillon, null, [])),
                _ => new HttpResponseMessage(HttpStatusCode.NotFound),
            };
            return Task.FromResult(reponse);
        }

        private static HttpResponseMessage Corps<T>(T corps) =>
            new(HttpStatusCode.OK) { Content = new StringContent(JsonSerializer.Serialize(corps, Json), Encoding.UTF8, "application/json") };
    }

    private static TicketDto Ticket(int n, DateOnly? echeance) => new(
        Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), $"PRJ-T{n}", Guid.NewGuid(), Guid.NewGuid(), $"Ticket {n}", null,
        default, null, n, false, null, null, null, null, null, echeance, null, AgentId, 1);

    private static ClaimsPrincipal Agent() => new(new ClaimsIdentity(
        [new Claim(ClaimTypes.NameIdentifier, AgentId.ToString()), new Claim(ClaimTypes.Name, "agent")], "test"));

    private static HttpClient Client(HttpMessageHandler h) => new(h) { BaseAddress = new Uri("http://localhost/") };

    private void PreparerLayout()
    {
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("fr-MA");
        Services.AddLocalization();
        Services.RemoveAll<IAuthorizationService>();
        Services.AddAuthorizationCore(Politiques.Enregistrer);
        Services.AddSingleton(new Gprojet.Front.Api.BffApiClient(Client(new ServeurFactice([]))));
        Services.AddSingleton<Gprojet.Front.Services.NotificationUiService>();
        Services.AddSingleton<Gprojet.Front.Services.ChargementService>();
        Services.AjouterChronometreVide();
        Services.AddSingleton(new RechercheService(new RechercheApiClient(Client(new ServeurFactice([])))));
        Services.AddCascadingAuthenticationState();
        Services.AddSingleton<AuthenticationStateProvider>(new Fournisseur(Agent()));
        Services.AddSingleton<UtilisateurCourantState>();
        Services.AddSingleton<FavorisNavigationService>();
        Services.AddSingleton<PwaService>();
        Services.AddSingleton<ParcoursAccueilService>();
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    private IRenderedComponent<MainLayout> RendreLayout() =>
        Render<MainLayout>(p => p.Add(l => l.Body, "<p>contenu</p>"));

    [Fact]
    public void Un_favori_ajoute_apparait_dans_le_menu()
    {
        PreparerLayout();
        var cut = RendreLayout();
        Services.GetRequiredService<NavigationManager>().NavigateTo("taches");
        cut.WaitForAssertion(() => cut.Find("#bouton-favori").GetAttribute("aria-pressed").Should().Be("false"));

        cut.Find("#bouton-favori").Click();

        cut.Find("#bouton-favori").GetAttribute("aria-pressed").Should().Be("true");
        cut.FindAll("ul[aria-labelledby='nav-favoris'] a[href='taches']").Should().HaveCount(1);
    }

    [Fact]
    public void Un_favori_enregistre_reapparait_au_chargement_et_les_pages_inconnues_sont_ecartees()
    {
        PreparerLayout();
        JSInterop.Setup<string?>("gpStockage.lire", inv => inv.Arguments[0] is string c && c.EndsWith(".favoris", StringComparison.Ordinal))
            .SetResult("[\"projets\",\"page-inexistante\"]");

        var cut = RendreLayout();

        cut.FindAll("ul[aria-labelledby='nav-favoris'] a[href='projets']").Should().HaveCount(1);
        cut.Markup.Should().NotContain("page-inexistante");
    }

    // Garde-fou de composition : la vraie application (Program.cs) doit enregistrer les services injectés par le layout et la page.
    [Fact]
    public void Program_enregistre_les_services_injectes_par_le_layout_et_ma_journee()
    {
        var racine = new DirectoryInfo(AppContext.BaseDirectory);
        while (racine is not null && !File.Exists(Path.Combine(racine.FullName, "CLAUDE.md")))
        {
            racine = racine.Parent;
        }

        var front = Path.Combine(racine!.FullName, "src", "Gprojet-Front");
        var programme = File.ReadAllText(Path.Combine(front, "Program.cs"));
        var injectes = File.ReadAllText(Path.Combine(front, "Layouts", "MainLayout.razor"))
            + File.ReadAllText(Path.Combine(front, "Pages", "Planification", "MaJournee.razor"));

        foreach (var service in new[] { nameof(FavorisNavigationService), nameof(MaJourneeService) })
        {
            injectes.Should().Contain(service, "le service doit être injecté pour que la garde ait un sens");
            programme.Should().Contain($"AddScoped<{service}>()", "sans enregistrement, l'application lève au démarrage du layout");
        }
    }

    [Fact]
    public void Ma_journee_ne_liste_que_les_echeances_du_jour_et_signale_le_temps_a_saisir()
    {
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("fr-MA");
        Services.AddLocalization();
        var http = Client(new ServeurFactice([Ticket(1, Aujourdhui), Ticket(2, Aujourdhui.AddDays(1)), Ticket(3, null)]));
        Services.AddSingleton<TimeProvider>(new Horloge());
        Services.AddSingleton(new PlanificationApiClient(http));
        Services.AddSingleton(new TempsApiClient(http));
        Services.AddSingleton<ChargementService>();
        Services.AddSingleton<PlanificationService>();
        Services.AddSingleton<MaJourneeService>();

        var cut = Render<MaJournee>();

        cut.WaitForAssertion(() => cut.Find(".liste-journee").TextContent.Should().Contain("PRJ-T1"));
        cut.Find(".liste-journee").TextContent.Should().NotContain("PRJ-T2").And.NotContain("PRJ-T3");
        cut.Find("section[aria-labelledby='mj-temps']").TextContent.Should().Contain("Aucun temps saisi");
        cut.Find("a[href='temps']").TextContent.Should().Contain("Saisir mon temps");
    }
}
