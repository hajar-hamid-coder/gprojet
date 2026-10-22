using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using Bunit;
using FluentAssertions;
using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Contracts.Organisation;
using Gprojet.Front.Api;
using Gprojet.Front.Auth;
using Gprojet.Front.Components;
using Gprojet.Front.Models.Organisation;
using Gprojet.Front.Pages.Organisation;
using Gprojet.Front.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Gprojet.Front.Tests;

[Trait("Category", "Organigramme")]
public sealed class OrganigrammeTests : BunitContext
{
    private sealed class Fournisseur(ClaimsPrincipal utilisateur) : AuthenticationStateProvider
    {
        public override Task<AuthenticationState> GetAuthenticationStateAsync() => Task.FromResult(new AuthenticationState(utilisateur));
    }

    private sealed class Simule(Func<HttpRequestMessage, HttpResponseMessage> f) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct) => Task.FromResult(f(r));
    }

    private static readonly Guid IdD = Guid.NewGuid(), IdV = Guid.NewGuid(), IdS = Guid.NewGuid();

    private static readonly EntiteOrganisationnelleDto Direction =
        new(IdD, "D1", "Direction des systèmes", "DSI", NiveauOrganigramme.Direction, null, Guid.NewGuid(), "d", true, "Karim Alami", 3, 1);

    private static readonly EntiteOrganisationnelleDto Division =
        new(IdV, "V1", "Division études", null, NiveauOrganigramme.Division, IdD, null, "d.v", true, null, 5, 1);

    private static readonly EntiteOrganisationnelleDto Service =
        new(IdS, "S1", "Service développement", "SD", NiveauOrganigramme.Service, IdV, null, "d.v.s", true, null, 8, 1);

    private static readonly EntiteOrganisationnelleDto[] TroisNiveaux = [Direction, Division, Service];

    public OrganigrammeTests()
    {
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("fr-MA");
        Services.AddLocalization();
        Services.AddLogging();
    }

    private void Preparer(Func<HttpRequestMessage, HttpResponseMessage> reponse, params string[] roles)
    {
        var identite = roles.Length == 0
            ? new ClaimsIdentity([new Claim(ClaimTypes.Name, "agent")], "test")
            : new ClaimsIdentity([new Claim(ClaimTypes.Name, "chef"), .. roles.Select(r => new Claim(ClaimTypes.Role, r))], "test");
        Services.RemoveAll<IAuthorizationService>(); // vraies politiques du front
        Services.AddAuthorizationCore(Politiques.Enregistrer);
        Services.AddCascadingAuthenticationState();
        Services.AddSingleton<AuthenticationStateProvider>(new Fournisseur(new ClaimsPrincipal(identite)));
        Services.AddSingleton<ChargementService>();
        Services.AddSingleton<NotificationUiService>();
        Services.AddSingleton<GestionnaireErreursUi>();
        Services.AddSingleton(new OrganisationApiClient(new HttpClient(new Simule(reponse)) { BaseAddress = new Uri("http://localhost/") }));
        Services.AddSingleton<OrganisationService>();
    }

    private static HttpResponseMessage Json<T>(T corps) => new(HttpStatusCode.OK) { Content = JsonContent.Create(corps) };

    private static HttpResponseMessage Agents(HttpRequestMessage _) =>
        Json(new PageDto<AgentDto>([], 0, 1, 10));

    [Fact]
    public void L_arbre_affiche_trois_niveaux_avec_responsable_et_effectif()
    {
        var cut = Render<ArbreOrganisation>(p => p.Add(a => a.Racines, NoeudOrganisation.Construire(TroisNiveaux)));

        var items = cut.FindAll("li[role=treeitem]");
        items.Select(i => i.GetAttribute("aria-level")).Should().Equal("1", "2", "3");
        cut.Find("ul[role=tree]").Should().NotBeNull();
        cut.Markup.Should().Contain("Direction des systèmes").And.Contain("Division études").And.Contain("Service développement");
        cut.Markup.Should().Contain("Karim Alami").And.Contain("Sans responsable").And.Contain("8 agent(s)");
        items[0].GetAttribute("aria-expanded").Should().Be("true");
        items[2].HasAttribute("aria-expanded").Should().BeFalse();
    }

    [Fact]
    public void L_arbre_se_replie_au_clavier()
    {
        var cut = Render<ArbreOrganisation>(p => p.Add(a => a.Racines, NoeudOrganisation.Construire(TroisNiveaux)));

        cut.Find("li[role=treeitem]").KeyDown(new Microsoft.AspNetCore.Components.Web.KeyboardEventArgs { Key = "ArrowLeft" });

        cut.FindAll("li[role=treeitem]").Should().HaveCount(1);
        cut.Find("li[role=treeitem]").GetAttribute("aria-expanded").Should().Be("false");
    }

    [Fact]
    public void L_arbre_vide_affiche_un_etat_vide()
    {
        var cut = Render<ArbreOrganisation>(p => p.Add(a => a.Racines, NoeudOrganisation.Construire([])));

        cut.Find(".empty-state .title").TextContent.Should().Be("Aucune entité dans votre périmètre");
        cut.FindAll("li").Should().BeEmpty();
    }

    [Fact]
    public void Le_formulaire_refuse_un_parent_incoherent_avec_le_message_partage()
    {
        Preparer(Agents, RolesApplication.Directeur);
        var soumis = false;
        var cut = Render<FormulaireCreationEntite>(p => p
            .Add(f => f.Entites, TroisNiveaux)
            .Add(f => f.OnValide, Microsoft.AspNetCore.Components.EventCallback.Factory.Create<FormulaireEntite>(this, _ => soumis = true)));

        cut.Find("#creer-code").Change("S2");
        cut.Find("#creer-libelle").Change("Nouveau service");
        cut.Find("#creer-niveau").Change(nameof(NiveauOrganigramme.Service));
        cut.Find("#creer-parent").Change(IdD.ToString()); // un service doit avoir une division pour parent
        cut.Find("form").Submit();

        var attendu = RegleOrganigramme.Verifier(NiveauOrganigramme.Service, NiveauOrganigramme.Direction);
        attendu.Should().NotBeNull();
        cut.Find(".validation-message").TextContent.Should().Be(attendu);
        soumis.Should().BeFalse();
    }

    [Fact]
    public void Le_formulaire_valide_envoie_la_saisie()
    {
        Preparer(Agents, RolesApplication.Directeur);
        FormulaireEntite? recu = null;
        var cut = Render<FormulaireCreationEntite>(p => p
            .Add(f => f.Entites, TroisNiveaux)
            .Add(f => f.OnValide, Microsoft.AspNetCore.Components.EventCallback.Factory.Create<FormulaireEntite>(this, f => recu = f)));

        cut.Find("#creer-code").Change("S2");
        cut.Find("#creer-libelle").Change("Nouveau service");
        cut.Find("#creer-niveau").Change(nameof(NiveauOrganigramme.Service));
        cut.Find("#creer-parent").Change(IdV.ToString());
        cut.Find("form").Submit();

        cut.FindAll(".validation-message").Should().BeEmpty();
        recu.Should().NotBeNull();
        recu!.VersDto().Should().Be(new CreerEntiteDto("S2", "Nouveau service", null, NiveauOrganigramme.Service, IdV));
    }

    [Fact]
    public void Les_actions_sont_masquees_pour_un_agent()
    {
        Preparer(Agents);
        var cut = Render<FicheEntite>(p => p.Add(f => f.Entite, Division));

        cut.FindAll(".fiche-actions").Should().BeEmpty();
        cut.FindAll("button.toolbar-btn").Should().BeEmpty();
        cut.Markup.Should().Contain("Disponible avec le module Projets");
    }

    [Fact]
    public void Les_actions_sont_visibles_pour_un_responsable()
    {
        Preparer(Agents, RolesApplication.ResponsableEntite);
        var cut = Render<FicheEntite>(p => p.Add(f => f.Entite, Division));

        cut.FindAll(".fiche-actions button").Select(b => b.TextContent.Trim())
            .Should().Equal("Ajouter une sous-entité", "Déplacer", "Nommer le responsable", "Désactiver");
    }

    [Fact]
    public void La_page_affiche_l_arbre_charge_depuis_l_api()
    {
        Preparer(_ => Json(TroisNiveaux), RolesApplication.Directeur);

        var cut = Render<Organigramme>();

        cut.WaitForAssertion(() => cut.FindAll("li[role=treeitem]").Should().HaveCount(3));
        cut.Find("h1").TextContent.Should().Be("Organigramme");
    }

    [Fact]
    public void La_page_affiche_un_etat_vide_puis_une_erreur_avec_reessai()
    {
        Preparer(_ => Json(Array.Empty<EntiteOrganisationnelleDto>()));
        var vide = Render<Organigramme>();
        vide.WaitForAssertion(() => vide.Find(".empty-state .title").TextContent.Should().Be("Aucune entité dans votre périmètre"));
    }

    [Fact]
    public void La_page_affiche_une_erreur_avec_reessai_quand_l_api_echoue()
    {
        Preparer(_ => new HttpResponseMessage(HttpStatusCode.InternalServerError));

        var cut = Render<Organigramme>();

        cut.WaitForAssertion(() => cut.Find("[role=alert].empty-state .title").TextContent.Should().Be("Impossible de charger l'organigramme"));
        cut.Find("[role=alert] button").TextContent.Should().Be("Réessayer");
    }

    [Theory]
    [InlineData("creer", "form-creer-titre")]
    [InlineData("deplacer", "form-deplacer-titre")]
    [InlineData("nommer", "form-nommer-titre")]
    [InlineData("desactiver", "desactiver-titre")]
    public void Le_formulaire_recoit_le_focus_a_l_ouverture_et_le_bouton_a_la_fermeture(string action, string titreId)
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Preparer(r => r.RequestUri!.AbsolutePath.Contains("agents") ? Agents(r) : Json(TroisNiveaux), RolesApplication.Directeur);
        var cut = Render<Organigramme>();
        cut.WaitForAssertion(() => cut.FindAll("li[role=treeitem]").Should().HaveCount(3));
        cut.FindAll("li[role=treeitem] .arbre-ligne")[1].Click(); // la division : toutes les actions y sont proposées

        cut.WaitForAssertion(() => cut.Find("#org-action-" + action));
        cut.Find("#org-action-" + action).Click();

        cut.WaitForAssertion(() => JSInterop.Invocations.Should().Contain(i => i.Identifier == "gpFocus.titre" && (string?)i.Arguments[0] == titreId));
        cut.Find("#" + titreId).GetAttribute("tabindex").Should().Be("-1");

        cut.FindAll(".formulaire-actions button[type=button]")[^1].Click(); // Annuler (dernier bouton)

        cut.WaitForAssertion(() => JSInterop.Invocations.Should().Contain(i => i.Identifier == "gpFocus.bouton" && (string?)i.Arguments[0] == "org-action-" + action));
    }
}
