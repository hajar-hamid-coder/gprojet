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
using Gprojet.Front.Pages.Projets;
using Gprojet.Front.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Gprojet.Front.Tests;

[Trait("Category", "Projets")]
public sealed class ProjetsTests : BunitContext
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
    private static readonly Guid ProjetId = Guid.NewGuid();
    private static readonly Guid EntiteId = Guid.NewGuid();

    private static readonly ProjetResumeDto Resume = new(ProjetId, "PRJ-001", "Portail citoyen", Web.Id, PrioriteProjet.Haute,
        StatutDeProjet.EnCours, MeteoProjet.Orange, EntiteId, EntiteId, null, null, null, 40m);

    private static readonly ProjetDto Fiche = new(ProjetId, "PRJ-001", "Portail citoyen", "Une description", null, null, Web.Id,
        PrioriteProjet.Haute, StatutDeProjet.EnCours, ClassificationProjet.Interne, Guid.NewGuid(), EntiteId, EntiteId, null, null, null,
        [new PhaseProjetDto(Guid.NewGuid(), 1, "Cadrage", null, null, null, ModeEnchainementPhase.Sequentiel, null)], 1);

    private readonly List<(HttpMethod Methode, string Url, string? Corps)> _requetes = [];
    private readonly List<string> _urls = [];

    public ProjetsTests()
    {
        CultureInfo.CurrentUICulture = CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-MA");
        Services.AddLocalization();
        Services.AddLogging();
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    private static HttpResponseMessage Json<T>(T corps, HttpStatusCode statut = HttpStatusCode.OK) => new(statut) { Content = JsonContent.Create(corps) };

    private static HttpResponseMessage Probleme(HttpStatusCode statut, string detail) =>
        new(statut) { Content = new StringContent($$"""{"title":"Requête invalide","detail":"{{detail}}"}""", System.Text.Encoding.UTF8, "application/problem+json") };

    private static HttpResponseMessage Reponse(HttpRequestMessage r) => r.RequestUri!.AbsolutePath switch
    {
        "/api/projets/entites-creation" => Json(new[] { new EntiteCreationDto(EntiteId, "S1", "Service 1", NiveauOrganigramme.Service) }),
        "/api/projets" when r.Method == HttpMethod.Get => Json(new PageDto<ProjetResumeDto>([Resume], 1, 1, 25)),
        "/api/projets" => Json(Fiche, HttpStatusCode.Created),
        "/api/projets/types-projet" => Json(new[] { Web }),
        "/api/organisation/entites" => Json(Array.Empty<EntiteOrganisationnelleDto>()),
        var p when p.EndsWith("/modeles-phases", StringComparison.Ordinal) =>
            Json(new[] { new ModelePhaseDto(Guid.NewGuid(), Web.Id, 1, "Cadrage", null, null, null, ModeEnchainementPhase.Sequentiel, null, 1) }),
        var p when p == $"/api/projets/{ProjetId}" => Json(Fiche),
        var p when p.EndsWith("/membres", StringComparison.Ordinal) =>
            Json(new[] { new MembreProjetDto(Guid.NewGuid(), ProjetId, Guid.NewGuid(), RoleDeProjet.ChefProjet, 50m, null, null, null, 1, null, "Amina Alaoui") }),
        var p when p.EndsWith("/historique", StringComparison.Ordinal) =>
            Json(new[] { new HistoriqueProjetDto(1, ProjetId, DateTimeOffset.UtcNow, "Creation", null, null, null, "Amina Alaoui") }),
        var p when p.EndsWith("/jalons", StringComparison.Ordinal) => Json(Array.Empty<JalonDto>()),
        _ => new HttpResponseMessage(HttpStatusCode.NoContent),
    };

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
        HttpClient Client() => new(new Simule((r, corps) =>
        {
            _requetes.Add((r.Method, r.RequestUri!.AbsolutePath, corps));
            _urls.Add(r.RequestUri.PathAndQuery);
            return surcharge?.Invoke(r, corps) ?? Reponse(r);
        }))
        { BaseAddress = new Uri("http://localhost/") };
        Services.AddSingleton(new ProjetsApiClient(Client()));
        Services.AddSingleton(new TypesProjetApiClient(Client()));
        Services.AddSingleton(new OrganisationApiClient(Client()));
        Services.AddSingleton<ProjetsService>();
        Services.AddSingleton<TypesProjetService>();
        Services.AddSingleton<OrganisationService>();
    }

    [Fact]
    public void Le_bouton_Nouveau_projet_est_absent_pour_un_agent()
    {
        Preparer();

        var cut = Render<Portefeuille>();

        cut.WaitForElement("tbody tr");
        cut.FindAll("a").Where(a => a.TextContent.Contains("Nouveau projet")).Should().BeEmpty();
    }

    [Fact]
    public void Le_bouton_Nouveau_projet_est_present_pour_un_chef()
    {
        Preparer(roles: RolesApplication.DroitCreerProjet);

        var cut = Render<Portefeuille>();

        cut.WaitForElement("tbody tr");
        cut.Find("a.toolbar-btn.primary").GetAttribute("href").Should().Be("projets/nouveau");
    }

    [Fact]
    public void Le_portefeuille_affiche_les_projets_et_envoie_les_filtres_de_l_url()
    {
        Preparer();
        Services.GetRequiredService<NavigationManager>().NavigateTo("/projets?statut=EnCours&priorite=Haute&page=1");

        var cut = Render<Portefeuille>();

        cut.WaitForElement("tbody tr").TextContent.Should().Contain("PRJ-001").And.Contain("Portail citoyen").And.Contain("Projet web");
        _urls.Should().Contain(u => u.StartsWith("/api/projets?", StringComparison.Ordinal) && u.Contains("statut=EnCours") && u.Contains("priorite=Haute"));
        cut.Find("#f-statut").GetAttribute("value").Should().Be("EnCours");
    }

    [Fact]
    public void Etat_vide_du_portefeuille()
    {
        Preparer((r, _) => r.RequestUri!.AbsolutePath == "/api/projets" ? Json(new PageDto<ProjetResumeDto>([], 0, 1, 25)) : Reponse(r));

        var cut = Render<Portefeuille>();

        cut.WaitForAssertion(() => cut.Find(".empty-state .title").TextContent.Should().Be("Aucun projet."));
    }

    [Fact]
    public void Etat_erreur_du_portefeuille_avec_reessayer()
    {
        Preparer((r, _) => r.RequestUri!.AbsolutePath == "/api/projets" ? new HttpResponseMessage(HttpStatusCode.InternalServerError) : Reponse(r));

        var cut = Render<Portefeuille>();

        cut.WaitForAssertion(() => cut.Find("[role=alert] button").TextContent.Should().Be("Réessayer"));
    }

    [Fact]
    public void L_assistant_est_refuse_a_un_agent()
    {
        Preparer();

        var cut = Render<NouveauProjet>();

        cut.WaitForAssertion(() => cut.Find("[role=alert] .title").TextContent.Should().Contain("pas le droit"));
        cut.FindAll("form").Should().BeEmpty();
    }

    private IRenderedComponent<NouveauProjet> RendreAssistant(Func<HttpRequestMessage, string?, HttpResponseMessage>? surcharge = null)
    {
        Preparer(surcharge, RolesApplication.DroitCreerProjet);
        var cut = Render<NouveauProjet>();
        cut.WaitForElement("#np-intitule");
        return cut;
    }

    private static void Suivant(IRenderedComponent<NouveauProjet> cut) =>
        cut.FindAll("button").First(b => b.TextContent.Contains("Suivant")).Click();

    [Fact]
    public void L_assistant_refuse_d_avancer_tant_que_l_etape_est_invalide_puis_avance()
    {
        var cut = RendreAssistant();

        Suivant(cut); // intitulé et type absents
        cut.Find("#np-etape").TextContent.Should().Be("Identification");
        cut.FindAll(".validation-message").Should().NotBeEmpty();

        cut.Find("#np-intitule").Change("Portail citoyen");
        Suivant(cut); // type toujours absent
        cut.Find("#np-etape").TextContent.Should().Be("Identification");

        cut.Find("#np-type").Change(Web.Id.ToString());
        Suivant(cut);
        cut.Find("#np-etape").TextContent.Should().Be("Cadrage");
        cut.Find("li[aria-current=step]").TextContent.Should().Contain("Cadrage");
    }

    [Fact]
    public void L_assistant_valide_les_dates_de_l_etape_de_cadrage()
    {
        var cut = RendreAssistant();
        cut.Find("#np-intitule").Change("Portail citoyen");
        cut.Find("#np-type").Change(Web.Id.ToString());
        Suivant(cut);

        cut.Find("#np-debut").Change("2026-12-01");
        cut.Find("#np-fin").Change("2026-11-01");
        Suivant(cut);
        cut.Find("#np-etape").TextContent.Should().Be("Cadrage");
        cut.Markup.Should().Contain("précède");

        cut.Find("#np-fin").Change("2027-01-01");
        Suivant(cut);
        cut.Find("#np-etape").TextContent.Should().Be("Récapitulatif");
        cut.WaitForAssertion(() => cut.Find(".phases-liste").TextContent.Should().Contain("Cadrage"));
    }

    [Fact]
    public void La_creation_poste_le_projet_puis_ouvre_la_fiche()
    {
        var cut = RendreAssistant();
        cut.Find("#np-intitule").Change("Portail citoyen");
        cut.Find("#np-type").Change(Web.Id.ToString());
        Suivant(cut);
        Suivant(cut);

        cut.Find("form").Submit();

        cut.WaitForAssertion(() => Services.GetRequiredService<NavigationManager>().Uri.Should().EndWith($"/projets/{ProjetId}"));
        _requetes.Should().Contain(r => r.Methode == HttpMethod.Post && r.Url == "/api/projets" && r.Corps!.Contains("Portail citoyen"));
    }

    private static readonly EntiteCreationDto[] DeuxEntites =
    [
        new(EntiteId, "S1", "Service 1", NiveauOrganigramme.Service),
        new(Guid.NewGuid(), "S2", "Service 2", NiveauOrganigramme.Service),
    ];

    private static HttpResponseMessage AvecDeuxEntites(HttpRequestMessage r) =>
        r.RequestUri!.AbsolutePath == "/api/projets/entites-creation" ? Json(DeuxEntites) : Reponse(r);

    private static void AllerAuCadrage(IRenderedComponent<NouveauProjet> cut)
    {
        cut.Find("#np-intitule").Change("Portail citoyen");
        cut.Find("#np-type").Change(Web.Id.ToString());
        Suivant(cut);
        Suivant(cut);
    }

    [Fact]
    public void Avec_une_seule_entite_l_etape_entite_est_absente_et_EntiteId_n_est_pas_transmis()
    {
        var cut = RendreAssistant();
        AllerAuCadrage(cut);

        cut.Find("#np-etape").TextContent.Should().Be("Récapitulatif");
        cut.Find("form").Submit();

        cut.WaitForAssertion(() => _requetes.Should().Contain(r => r.Methode == HttpMethod.Post && r.Url == "/api/projets"));
        _requetes.Last(r => r.Methode == HttpMethod.Post).Corps.Should().Contain("\"entiteId\":null");
    }

    [Fact]
    public void Avec_plusieurs_entites_l_etape_entite_est_obligatoire_et_transmise()
    {
        var cut = RendreAssistant((r, _) => AvecDeuxEntites(r));
        AllerAuCadrage(cut);

        cut.Find("#np-etape").TextContent.Should().Be("Entité");
        Suivant(cut); // entité non choisie
        cut.Find("#np-etape").TextContent.Should().Be("Entité");
        cut.Find("[role=alert]").TextContent.Should().Contain("Choisissez l'entité");

        cut.Find("#np-entite").Change(DeuxEntites[1].Id.ToString());
        Suivant(cut);
        cut.Find("#np-etape").TextContent.Should().Be("Récapitulatif");
        cut.Find(".recap").TextContent.Should().Contain("Service 2");
        cut.Find("form").Submit();

        cut.WaitForAssertion(() => _requetes.Should().Contain(r => r.Methode == HttpMethod.Post && r.Url == "/api/projets"));
        _requetes.Last(r => r.Methode == HttpMethod.Post).Corps.Should().Contain(DeuxEntites[1].Id.ToString());
    }

    [Fact]
    public void Un_400_type_inconnu_s_affiche_en_erreur_sans_faire_apparaitre_l_etape_entite()
    {
        var cut = RendreAssistant((r, _) => r.Method == HttpMethod.Post && r.RequestUri!.AbsolutePath == "/api/projets"
            ? Probleme(HttpStatusCode.BadRequest, "Type de projet inconnu.")
            : Reponse(r));
        AllerAuCadrage(cut);

        cut.Find("form").Submit();

        cut.WaitForAssertion(() => cut.Find("[role=alert]").TextContent.Should().Contain("Type de projet inconnu."));
        cut.Find("#np-etape").TextContent.Should().Be("Récapitulatif");
        cut.FindAll("li").Select(l => l.TextContent).Should().NotContain(t => t.Contains("Entité"));
    }

    [Fact]
    public void La_fiche_expose_des_onglets_accessibles_au_clavier_et_charge_a_la_demande()
    {
        Preparer(roles: RolesApplication.DroitCreerProjet);

        var cut = Render<FicheProjet>(p => p.Add(c => c.ProjetId, ProjetId));

        cut.WaitForElement("[role=tablist]");
        var onglets = cut.FindAll("[role=tab]");
        onglets.Should().HaveCount(7);
        onglets.Select(o => o.GetAttribute("aria-selected")).Should().Equal("true", "false", "false", "false", "false", "false", "false");
        cut.Find("[role=tabpanel]").GetAttribute("aria-labelledby").Should().Be(onglets[0].Id);
        cut.Markup.Should().Contain("Une description");
        _requetes.Should().NotContain(r => r.Url.EndsWith("/membres", StringComparison.Ordinal));

        cut.Find("[role=tablist]").KeyDown(new Microsoft.AspNetCore.Components.Web.KeyboardEventArgs { Key = "ArrowRight" });
        cut.FindAll("[role=tab]")[1].GetAttribute("aria-selected").Should().Be("true");
        cut.Find("[role=tabpanel]").TextContent.Should().Contain("Cadrage");

        cut.FindAll("[role=tab]")[2].Click();
        cut.WaitForAssertion(() => cut.Find("[role=tabpanel] tbody").TextContent.Should().Contain("Amina Alaoui").And.Contain("Chef de projet"));

        cut.FindAll("[role=tab]")[3].Click();
        cut.WaitForAssertion(() => cut.Find("[role=tabpanel] .empty-state .title").TextContent.Should().Be("Aucun jalon."));

        cut.Find("[role=tablist]").KeyDown(new Microsoft.AspNetCore.Components.Web.KeyboardEventArgs { Key = "End" });
        cut.WaitForAssertion(() => cut.Find("[role=tabpanel] tbody").TextContent.Should().Contain("Création"));
    }

    [Fact]
    public void La_fiche_introuvable_affiche_une_erreur()
    {
        Preparer((r, _) => r.RequestUri!.AbsolutePath == $"/api/projets/{ProjetId}" ? new HttpResponseMessage(HttpStatusCode.NotFound) : Reponse(r));

        var cut = Render<FicheProjet>(p => p.Add(c => c.ProjetId, ProjetId));

        cut.WaitForAssertion(() => cut.Find("[role=alert] .title").TextContent.Should().Be("Impossible de charger ce projet."));
    }
}
