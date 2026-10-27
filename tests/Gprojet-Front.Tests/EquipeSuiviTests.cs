using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using Bunit;
using FluentAssertions;
using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Contracts.Organisation;
using Gprojet.Backend.Contracts.Projets;
using Gprojet.Front.Api;
using Gprojet.Front.Auth;
using Gprojet.Front.Components;
using Gprojet.Front.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Gprojet.Front.Tests;

[Trait("Category", "Projets")]
public sealed class EquipeSuiviTests : BunitContext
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

    private static readonly Guid ProjetId = Guid.NewGuid();
    private static readonly Guid Service = Guid.NewGuid();
    private static readonly Guid AutreService = Guid.NewGuid();

    private static AgentDto Agent(string nom, Guid entite, bool actif = true) =>
        new(Guid.NewGuid(), "M" + nom, nom, "Prenom", nom + "@x.ma", null, entite, "S", null, null, 40m, actif, [], 1);

    private readonly AgentDto _libre = Agent("Libre", Service);
    private readonly AgentDto _inactif = Agent("Inactif", Service, false);
    private readonly AgentDto _dejaMembre = Agent("Membre", Service);
    private readonly AgentDto _ailleurs = Agent("Ailleurs", AutreService);
    private readonly List<(HttpMethod Methode, string Url, string? Corps)> _requetes = [];
    private string? _avertissement;

    public EquipeSuiviTests()
    {
        CultureInfo.CurrentUICulture = CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-MA");
        Services.AddLocalization();
        Services.AddLogging();
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    private void Preparer(params string[] roles)
    {
        var identite = new ClaimsIdentity([new Claim(ClaimTypes.Name, "M001"), .. roles.Select(r => new Claim(ClaimTypes.Role, r))], "test");
        Services.RemoveAll<IAuthorizationService>();
        Services.AddAuthorizationCore(Politiques.Enregistrer);
        Services.AddCascadingAuthenticationState();
        Services.AddSingleton<AuthenticationStateProvider>(new Fournisseur(new ClaimsPrincipal(identite)));
        Services.AddSingleton<ChargementService>();
        Services.AddSingleton<NotificationUiService>();
        Services.AddSingleton<GestionnaireErreursUi>();
        HttpClient Client() => new(new Simule((r, corps) =>
        {
            _requetes.Add((r.Method, r.RequestUri!.PathAndQuery, corps));
            var chemin = r.RequestUri.AbsolutePath;
            if (chemin == "/api/organisation/agents")
            {
                AgentDto[] tous = [_libre, _inactif, _dejaMembre, _ailleurs]; // le serveur renvoie aussi des agents hors filtre : le front re-filtre
                return new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new PageDto<AgentDto>(tous, tous.Length, 1, 100)) };
            }

            if (chemin.EndsWith("/membres", StringComparison.Ordinal) && r.Method == HttpMethod.Post)
            {
                var m = new MembreProjetDto(Guid.NewGuid(), ProjetId, _libre.Id, RoleDeProjet.Membre, 100m, null, null, null, 1, _avertissement);
                return new HttpResponseMessage(HttpStatusCode.Created) { Content = JsonContent.Create(m) };
            }

            return new HttpResponseMessage(HttpStatusCode.NoContent);
        }))
        { BaseAddress = new Uri("http://localhost/") };
        Services.AddSingleton(new ProjetsApiClient(Client()));
        Services.AddSingleton(new OrganisationApiClient(Client()));
        Services.AddSingleton<ProjetsService>();
        Services.AddSingleton<OrganisationService>();
    }

    private static ElementRaidDto Raid(TypeDeRaid type, string titre, short? p, short? i, StatutDeRaid statut = StatutDeRaid.Ouvert) =>
        new(Guid.NewGuid(), ProjetId, type, titre, null, p, i, p * i is { } c ? (short)c : null, statut, null, null, null, 1);

    private IRenderedComponent<OngletEquipe> RendreEquipe(bool peutGerer) =>
        Render<OngletEquipe>(p => p
            .Add(c => c.ProjetId, ProjetId)
            .Add(c => c.EntitePorteuseId, Service)
            .Add(c => c.PeutGerer, peutGerer)
            .Add(c => c.Membres, [new MembreProjetDto(Guid.NewGuid(), ProjetId, _dejaMembre.Id, RoleDeProjet.Membre, 50m, null, null, null, 1, null, "Prenom Membre")]));

    [Fact]
    public void La_matrice_place_un_risque_P4_I5_dans_la_cellule_et_nulle_part_ailleurs()
    {
        var cut = Render<MatriceRisques>(p => p.Add(c => c.Elements, [Raid(TypeDeRaid.Risque, "Fuite de donnees", 4, 5)]));

        var cellules = cut.FindAll("td.matrice-cellule");
        cellules.Should().HaveCount(25);
        var cible = cut.Find("td[data-probabilite='4'][data-impact='5']");
        cible.TextContent.Should().Contain("Fuite de donnees").And.Contain("1");
        cible.GetAttribute("aria-label").Should().Contain("Probabilité 4").And.Contain("impact 5").And.Contain("1 risque");
        cible.ClassList.Should().Contain("crit-4"); // 4 x 5 = 20
        cellules.Where(c => c.TextContent.Contains("Fuite", StringComparison.Ordinal)).Should().ContainSingle();
        cut.FindAll("tbody th[scope='row']").Select(t => t.TextContent.Trim()).Should().Equal("Probabilité 5", "Probabilité 4", "Probabilité 3", "Probabilité 2", "Probabilité 1");
    }

    [Fact]
    public void La_matrice_ignore_les_risques_clos_annules_et_les_elements_qui_ne_sont_pas_des_risques()
    {
        var cut = Render<MatriceRisques>(p => p.Add(c => c.Elements,
        [
            Raid(TypeDeRaid.Risque, "Clos", 2, 2, StatutDeRaid.Clos),
            Raid(TypeDeRaid.Risque, "Annule", 3, 3, StatutDeRaid.Annule),
            Raid(TypeDeRaid.Action, "Une action", 1, 1),
            Raid(TypeDeRaid.Risque, "Actif", 1, 1, StatutDeRaid.EnCours),
        ]));

        cut.FindAll("td.matrice-cellule").Where(c => c.TextContent.Trim().Length > 0).Should().ContainSingle()
            .Which.GetAttribute("data-probabilite").Should().Be("1");
        cut.Markup.Should().NotContain("Clos</li>").And.NotContain("Annule</li>").And.NotContain("Une action");
    }

    [Fact]
    public void L_ajout_d_equipe_ne_propose_que_les_agents_actifs_du_service_porteur_non_membres()
    {
        Preparer();
        var cut = RendreEquipe(true);

        cut.Find("#eq-ajouter").Click();

        var options = cut.WaitForElement("#eq-agent").QuerySelectorAll("option").Where(o => o.GetAttribute("value") is { Length: > 0 }).ToList();
        options.Should().ContainSingle().Which.TextContent.Should().Contain("Libre");
        _requetes.Should().Contain(r => r.Url.StartsWith("/api/organisation/agents?", StringComparison.Ordinal) && r.Url.Contains($"entiteId={Service}"));
    }

    [Fact]
    public void L_avertissement_de_surcharge_est_affiche_sans_bloquer_l_ajout()
    {
        Preparer();
        _avertissement = "Charge cumulée de 130 % sur la période.";
        var cut = RendreEquipe(true);
        cut.Find("#eq-ajouter").Click();
        cut.WaitForElement("#eq-agent").Change(_libre.Id.ToString());

        cut.Find("form").Submit();

        cut.WaitForAssertion(() => cut.Find(".message-avertissement").TextContent.Should().Contain("Charge cumulée de 130 %"));
        _requetes.Should().Contain(r => r.Methode == HttpMethod.Post && r.Url.EndsWith("/membres", StringComparison.Ordinal));
        cut.FindAll("[role='dialog']").Should().BeEmpty();
    }

    [Fact]
    public void Sans_l_indicateur_PeutGererEquipe_aucun_bouton_d_ecriture_n_apparait_meme_avec_le_role()
    {
        Preparer(RolesApplication.DroitGererEquipe); // le rôle seul ne suffit plus : il faut un chef de service de ce projet

        var cut = RendreEquipe(false);

        cut.FindAll("#eq-ajouter").Should().BeEmpty();
        cut.FindAll("td button").Should().BeEmpty();
        cut.FindAll("th").Select(t => t.TextContent.Trim()).Should().NotContain("Action");
    }

    [Fact]
    public void Un_risque_sans_probabilite_est_refuse_par_le_formulaire()
    {
        Preparer();
        var cut = Render<OngletRaid>(p => p.Add(c => c.ProjetId, ProjetId).Add(c => c.Elements, []).Add(c => c.PeutEcrire, true));
        cut.Find("#rd-ajouter").Click();
        cut.WaitForElement("#rd-titre").Change("Perte du fournisseur");

        cut.Find("form").Submit();

        cut.WaitForAssertion(() => cut.Markup.Should().Contain("La probabilité est obligatoire").And.Contain("impact est obligatoire"));
        _requetes.Should().NotContain(r => r.Methode == HttpMethod.Post);
    }

    [Fact]
    public void Sans_capacite_les_boutons_jalons_et_raid_sont_masques()
    {
        Preparer();
        var jalon = new JalonDto(Guid.NewGuid(), ProjetId, null, "Recette", new DateOnly(2026, 12, 1), null, StatutDeJalon.AVenir, 1);

        var jalons = Render<OngletJalons>(p => p.Add(c => c.ProjetId, ProjetId).Add(c => c.Jalons, [jalon]));
        var raid = Render<OngletRaid>(p => p.Add(c => c.ProjetId, ProjetId).Add(c => c.Elements, [Raid(TypeDeRaid.Action, "Relancer", null, null)]));

        var avecDroit = Render<OngletJalons>(p => p.Add(c => c.ProjetId, ProjetId).Add(c => c.Jalons, [jalon]).Add(c => c.PeutEcrire, true));
        avecDroit.Find("#jl-ajouter").Should().NotBeNull();
        avecDroit.FindAll("td button").Should().HaveCount(2);
        jalons.FindAll("button").Should().BeEmpty();
        raid.FindAll("td button").Should().BeEmpty();
        raid.FindAll("#rd-ajouter").Should().BeEmpty();
    }
}
