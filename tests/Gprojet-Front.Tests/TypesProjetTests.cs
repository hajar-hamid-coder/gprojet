using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using Bunit;
using FluentAssertions;
using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Contracts.Projets;
using Gprojet.Front.Api;
using Gprojet.Front.Auth;
using Gprojet.Front.Pages.Projets;
using Gprojet.Front.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Gprojet.Front.Tests;

[Trait("Category", "TypesProjet")]
public sealed class TypesProjetTests : BunitContext
{
    private sealed class Fournisseur(ClaimsPrincipal utilisateur) : AuthenticationStateProvider
    {
        public override Task<AuthenticationState> GetAuthenticationStateAsync() => Task.FromResult(new AuthenticationState(utilisateur));
    }

    private sealed class Simule(Func<HttpRequestMessage, string?, HttpResponseMessage> f) : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct) =>
            f(r, r.Content is null ? null : await r.Content.ReadAsStringAsync(ct));
    }

    private static readonly TypeProjetDto Web = new(Guid.NewGuid(), "WEB", "Projet web", null, true, 1);

    private static readonly ModelePhaseDto[] Phases =
    [
        new(Guid.NewGuid(), Web.Id, 1, "Cadrage", null, null, null, ModeEnchainementPhase.Sequentiel, null, 1),
        new(Guid.NewGuid(), Web.Id, 2, "Réalisation", null, null, null, ModeEnchainementPhase.Chevauchement, 30m, 1),
    ];

    private readonly List<(HttpMethod Methode, string Url, string? Corps)> _requetes = [];

    public TypesProjetTests()
    {
        CultureInfo.CurrentUICulture = CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-MA");
        Services.AddLocalization();
        Services.AddLogging();
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    private static HttpResponseMessage Json<T>(T corps) => new(HttpStatusCode.OK) { Content = JsonContent.Create(corps) };

    private void Preparer(Func<HttpRequestMessage, string?, HttpResponseMessage>? surcharge = null, params string[] roles)
    {
        var identite = new ClaimsIdentity([new Claim(ClaimTypes.Name, "M001"), .. roles.Select(r => new Claim(ClaimTypes.Role, r))], "test");
        Services.RemoveAll<IAuthorizationService>();
        Services.AddAuthorizationCore(Politiques.Enregistrer);
        Services.AddCascadingAuthenticationState();
        Services.AddSingleton<AuthenticationStateProvider>(new Fournisseur(new ClaimsPrincipal(identite)));
        Services.AddSingleton<ChargementService>();
        Services.AddSingleton<NotificationUiService>();
        Services.AddSingleton<GestionnaireErreursUi>();
        Services.AddSingleton(new TypesProjetApiClient(new HttpClient(new Simule((r, corps) =>
        {
            _requetes.Add((r.Method, r.RequestUri!.AbsolutePath, corps));
            return surcharge?.Invoke(r, corps) ?? Reponse(r);
        }))
        { BaseAddress = new Uri("http://localhost/") }));
        Services.AddSingleton<TypesProjetService>();
    }

    private static HttpResponseMessage Reponse(HttpRequestMessage r) => r.RequestUri!.AbsolutePath switch
    {
        "/api/projets/types-projet" when r.Method == HttpMethod.Get => Json(new[] { Web }),
        var p when p.EndsWith("/modeles-phases", StringComparison.Ordinal) && r.Method == HttpMethod.Get => Json(Phases),
        var p when p.EndsWith("/modeles-phases/ordre", StringComparison.Ordinal) =>
            Json(new[] { Phases[1] with { Ordre = 1 }, Phases[0] with { Ordre = 2 } }),
        _ => new HttpResponseMessage(HttpStatusCode.NoContent),
    };

    private IRenderedComponent<TypesProjet> RendreEtOuvrirPhases()
    {
        var cut = Render<TypesProjet>();
        cut.WaitForElement("button[aria-label='Voir les phases du type Projet web']").Click();
        cut.WaitForElement("#tp-phases-titre");
        return cut;
    }

    [Fact]
    public void Etat_vide_quand_aucun_type()
    {
        Preparer((r, _) => r.RequestUri!.AbsolutePath == "/api/projets/types-projet" ? Json(Array.Empty<TypeProjetDto>()) : Reponse(r), RolesApplication.Directeur);

        var cut = Render<TypesProjet>();

        cut.WaitForAssertion(() => cut.Find(".empty-state .title").TextContent.Should().Be("Aucun type de projet défini."));
    }

    [Fact]
    public void Etat_erreur_avec_reessayer_quand_le_chargement_echoue()
    {
        Preparer((_, _) => new HttpResponseMessage(HttpStatusCode.InternalServerError), RolesApplication.Directeur);

        var cut = Render<TypesProjet>();

        cut.WaitForAssertion(() => cut.Find("[role=alert] button").TextContent.Should().Be("Réessayer"));
    }

    [Fact]
    public void Un_administrateur_voit_les_phases_et_les_actions_d_ecriture()
    {
        Preparer(roles: RolesApplication.Directeur);

        var cut = RendreEtOuvrirPhases();

        cut.FindAll("section")[1].QuerySelectorAll("tbody tr").Should().HaveCount(2);
        cut.Markup.Should().Contain("Chevauchement (30 %)");
        cut.Find("button[aria-label='Monter la phase Cadrage']").HasAttribute("disabled").Should().BeTrue();
        cut.Find("button[aria-label='Descendre la phase Cadrage']").HasAttribute("disabled").Should().BeFalse();
        cut.Find("button[aria-label='Supprimer le type Projet web']").Should().NotBeNull();
    }

    [Fact]
    public void Un_agent_simple_lit_sans_actions_d_ecriture()
    {
        Preparer();

        var cut = RendreEtOuvrirPhases();

        cut.FindAll("button[aria-label^='Monter'], button[aria-label^='Supprimer'], button[aria-label^='Modifier']").Should().BeEmpty();
        cut.FindAll("button").Where(b => b.TextContent.Contains("Ajouter")).Should().BeEmpty();
    }

    [Fact]
    public void Descendre_une_phase_envoie_la_liste_complete_reordonnee()
    {
        Preparer(roles: RolesApplication.Directeur);
        var cut = RendreEtOuvrirPhases();

        cut.Find("button[aria-label='Descendre la phase Cadrage']").Click();

        cut.WaitForAssertion(() =>
        {
            var put = _requetes.Should().ContainSingle(q => q.Methode == HttpMethod.Put && q.Url.EndsWith("/modeles-phases/ordre", StringComparison.Ordinal)).Subject;
            put.Corps.Should().Contain(Phases[1].Id.ToString()).And.Contain(Phases[0].Id.ToString());
            put.Corps!.IndexOf(Phases[1].Id.ToString(), StringComparison.Ordinal).Should().BeLessThan(put.Corps.IndexOf(Phases[0].Id.ToString(), StringComparison.Ordinal));
        });
    }

    [Fact]
    public void La_suppression_d_un_type_utilise_affiche_le_conflit_dans_le_dialogue()
    {
        Preparer((r, _) => r.Method == HttpMethod.Delete
            ? new HttpResponseMessage(HttpStatusCode.Conflict) { Content = JsonContent.Create(new { title = "Conflit.", detail = "Ce type est utilisé par au moins un projet." }, options: null, mediaType: new("application/problem+json")) }
            : Reponse(r), RolesApplication.Directeur);
        var cut = Render<TypesProjet>();
        cut.WaitForElement("button[aria-label='Supprimer le type Projet web']").Click();

        cut.Find("[role=dialog] .toolbar-btn.primary").Click();

        cut.WaitForAssertion(() => cut.Find("[role=dialog] .message-erreur").TextContent.Should().Contain("utilisé par au moins un projet"));
    }
}
