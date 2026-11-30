using System.Globalization;
using System.Security.Claims;
using AngleSharp.Dom;
using Bunit;
using FluentAssertions;
using Gprojet.Backend.Contracts.Commun;
using Gprojet.Front.Components;
using Gprojet.Front.Pages.Commun;
using Gprojet.Front.Services;
using Gprojet.Front.State;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;

namespace Gprojet.Front.Tests;

/// <summary>Parcours d'accueil par rôle (une seule fois par utilisateur), info-bulles d'aide et page Aide.</summary>
[Trait("Category", "Accueil")]
public sealed class AccueilGuideTests : BunitContext
{
    private static readonly Guid AgentId = Guid.Parse("11111111-2222-3333-4444-555555555555");
    private static readonly string Cle = $"gp.accueil.{AgentId}.vu";

    private sealed class Fournisseur(ClaimsPrincipal utilisateur) : AuthenticationStateProvider
    {
        public override Task<AuthenticationState> GetAuthenticationStateAsync() => Task.FromResult(new AuthenticationState(utilisateur));
    }

    private static ClaimsPrincipal Utilisateur(params string[] roles) => new(new ClaimsIdentity(
        [new Claim(ClaimTypes.NameIdentifier, AgentId.ToString()), new Claim(ClaimTypes.Name, "agent"), .. roles.Select(r => new Claim(ClaimTypes.Role, r))], "test"));

    private void Preparer(ClaimsPrincipal utilisateur, string? lu = null, bool lectureEnEchec = false)
    {
        Services.AddLocalization();
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("fr-MA");
        JSInterop.Mode = JSRuntimeMode.Loose;
        var lecture = JSInterop.Setup<string?>("gpStockage.lire", inv => inv.Arguments[0] is string c && c.StartsWith("gp.accueil.", StringComparison.Ordinal));
        if (lectureEnEchec)
        {
            lecture.SetException(new JSException("stockage bloqué"));
        }
        else
        {
            lecture.SetResult(lu);
        }

        Services.AddCascadingAuthenticationState();
        Services.AddSingleton<AuthenticationStateProvider>(new Fournisseur(utilisateur));
        Services.AddSingleton<UtilisateurCourantState>();
        Services.AddSingleton<ParcoursAccueilService>();
    }

    private ParcoursAccueilService Service => Services.GetRequiredService<ParcoursAccueilService>();

    private static IElement Bouton(IRenderedComponent<ParcoursAccueil> cut, string texte) =>
        cut.FindAll("button").Single(b => b.TextContent.Trim() == texte);

    [Fact]
    public void Le_parcours_differe_selon_le_role()
    {
        // Le directeur porte le droit d'affecter et celui de créer un projet (claims émis par le BFF).
        Preparer(Utilisateur(RolesApplication.Directeur, RolesApplication.DroitAffecterDivision, RolesApplication.DroitCreerProjet));
        var chef = Render<ParcoursAccueil>();
        chef.WaitForAssertion(() => chef.Find(".accueil-corps h4").TextContent.Should().Be("Vos projets"));
        Service.Etapes.Select(e => e.Href).Should().Contain("projets/a-affecter");
        chef.Find(".accueil-progression").TextContent.Should().Be("Étape 1 sur 4");
    }

    [Fact]
    public void Un_agent_voit_un_parcours_d_agent_sans_etape_de_chef()
    {
        Preparer(Utilisateur());
        var agent = Render<ParcoursAccueil>();
        agent.WaitForAssertion(() => agent.Find(".accueil-corps h4").TextContent.Should().Be("Ma journée"));
        Service.Etapes.Select(e => e.Href).Should().Equal("ma-journee", "temps", "taches", "aide");
    }

    [Fact]
    public void Une_etape_n_est_proposee_que_si_son_role_peut_ouvrir_la_page()
    {
        Preparer(Utilisateur(RolesApplication.ChefService));
        var cut = Render<ParcoursAccueil>();
        cut.WaitForAssertion(() => cut.FindAll(".dialogue").Should().HaveCount(1));

        // Un chef de service sans droit d'affecter ni de créer : ni l'étape « affecter » ni « créer » ne sont proposées.
        Service.Etapes.Select(e => e.Href).Should().NotContain("projets/a-affecter").And.NotContain("projets/nouveau");
    }

    [Fact]
    public void Le_parcours_ne_s_affiche_qu_une_fois_et_se_memorise_par_utilisateur()
    {
        Preparer(Utilisateur());
        var cut = Render<ParcoursAccueil>();
        cut.WaitForAssertion(() => cut.FindAll(".dialogue").Should().HaveCount(1));

        Bouton(cut, "Passer").Click();

        cut.FindAll(".dialogue").Should().BeEmpty();
        JSInterop.Invocations.Single(i => i.Identifier == "gpStockage.ecrire").Arguments.Should().Equal(Cle, "1");
    }

    [Fact]
    public void Un_parcours_deja_vu_ne_reapparait_pas_au_chargement()
    {
        Preparer(Utilisateur(), lu: "1");
        var cut = Render<ParcoursAccueil>();
        cut.WaitForAssertion(() => Service.Etapes.Should().NotBeEmpty());

        cut.FindAll(".dialogue").Should().BeEmpty();
    }

    [Fact]
    public void Sans_session_authentifiee_aucun_parcours()
    {
        Preparer(new ClaimsPrincipal(new ClaimsIdentity()));
        var cut = Render<ParcoursAccueil>();

        cut.FindAll(".dialogue").Should().BeEmpty();
    }

    [Fact]
    public void Stockage_indisponible_le_parcours_reste_fermable_et_ne_boucle_pas()
    {
        Preparer(Utilisateur(), lectureEnEchec: true);
        var cut = Render<ParcoursAccueil>();
        cut.WaitForAssertion(() => cut.FindAll(".dialogue").Should().HaveCount(1));

        cut.Find(".dialogue").KeyDown(new KeyboardEventArgs { Key = "Escape" });
        cut.FindAll(".dialogue").Should().BeEmpty();

        // Un nouveau rendu pendant la même session ne le ré-affiche pas.
        var autre = Render<ParcoursAccueil>();
        autre.FindAll(".dialogue").Should().BeEmpty();
    }

    [Fact]
    public void Suivant_et_precedent_parcourent_les_etapes()
    {
        Preparer(Utilisateur());
        var cut = Render<ParcoursAccueil>();
        cut.WaitForAssertion(() => cut.FindAll(".dialogue").Should().HaveCount(1));

        Bouton(cut, "Suivant").Click();
        cut.Find(".accueil-progression").TextContent.Should().Be("Étape 2 sur 4");
        Bouton(cut, "Précédent").Click();
        cut.Find(".accueil-progression").TextContent.Should().Be("Étape 1 sur 4");
    }

    [Fact]
    public void La_page_Aide_rejoue_le_parcours()
    {
        Preparer(Utilisateur(), lu: "1");
        var parcours = Render<ParcoursAccueil>();
        parcours.WaitForAssertion(() => Service.Etapes.Should().NotBeEmpty());
        parcours.FindAll(".dialogue").Should().BeEmpty();

        var aide = Render<Aide>();
        aide.FindAll("button").Single(b => b.TextContent.Trim() == "Revoir le parcours d'accueil").Click();

        parcours.WaitForAssertion(() => parcours.FindAll(".dialogue").Should().HaveCount(1));
    }

    [Fact]
    public async Task L_info_bulle_s_ouvre_au_focus_se_ferme_avec_Echap_et_est_decrite_par_le_bouton()
    {
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("fr-MA");
        Services.AddLocalization();
        var cut = Render<InfoAide>(p => p.Add(x => x.Texte, "Texte d'aide"));
        var bouton = cut.Find("button.info-aide-bouton");
        var bulle = cut.Find("[role=tooltip]");

        bouton.GetAttribute("aria-label").Should().Be("Aide");
        bouton.GetAttribute("aria-describedby").Should().Be(bulle.Id);
        bulle.HasAttribute("hidden").Should().BeTrue();

        await bouton.TriggerEventAsync("onfocus", new FocusEventArgs());
        cut.Find("[role=tooltip]").HasAttribute("hidden").Should().BeFalse();
        cut.Find("[role=tooltip]").TextContent.Should().Be("Texte d'aide");

        cut.Find("button.info-aide-bouton").KeyDown(new KeyboardEventArgs { Key = "Escape" });
        cut.Find("[role=tooltip]").HasAttribute("hidden").Should().BeTrue();
    }

    [Fact]
    public async Task L_info_bulle_s_ouvre_au_survol_souris()
    {
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("fr-MA");
        Services.AddLocalization();
        var cut = Render<InfoAide>(p => p.Add(x => x.Texte, "Texte d'aide"));

        await cut.Find(".info-aide").TriggerEventAsync("onmouseenter", new MouseEventArgs());
        cut.Find("[role=tooltip]").HasAttribute("hidden").Should().BeFalse();

        await cut.Find(".info-aide").TriggerEventAsync("onmouseleave", new MouseEventArgs());
        cut.Find("[role=tooltip]").HasAttribute("hidden").Should().BeTrue();
    }
}
