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
using Gprojet.Front.Layouts;
using Gprojet.Front.Pages.Organisation;
using Gprojet.Front.Services;
using Gprojet.Front.State;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Gprojet.Front.Tests;

[Trait("Category", "Delegations")]
public sealed class DelegationsAbsencesTests : BunitContext
{
    private const string MessageDates = "La date de fin précède la date de début.";

    private sealed class Fournisseur(ClaimsPrincipal utilisateur) : AuthenticationStateProvider
    {
        public override Task<AuthenticationState> GetAuthenticationStateAsync() => Task.FromResult(new AuthenticationState(utilisateur));
    }

    private sealed class Simule(Func<HttpRequestMessage, string?, HttpResponseMessage> f) : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct) =>
            f(r, r.Content is null ? null : await r.Content.ReadAsStringAsync(ct));
    }

    private static readonly Guid Moi = Guid.NewGuid(), Chef = Guid.NewGuid(), IdDivision = Guid.NewGuid(), IdAgent = Guid.NewGuid();
    private static readonly DateOnly Aujourdhui = DateOnly.FromDateTime(DateTime.Today);

    private static readonly EntiteOrganisationnelleDto Division =
        new(IdDivision, "V1", "Division études", null, NiveauOrganigramme.Division, null, Moi, "v", true, "Moi", 3, 1);

    private static readonly AgentDto Agent = new(IdAgent, "M002", "Idrissi", "Sara", "s@hcp.ma", null, IdDivision, "V1", null, null, 40m, true, [], 1);

    private static DelegationDto Delegation(Guid delegant, Guid delegataire, int debut, int fin, string nom = "Karim Alami") =>
        new(Guid.NewGuid(), delegant, delegant == Moi ? "Moi Même" : nom, delegataire, delegataire == Moi ? "Moi Même" : "Sara Idrissi", IdDivision, "Division études",
            Aujourdhui.AddDays(debut), Aujourdhui.AddDays(fin), null, true, false, false, 1);

    private static string Iso(int jours) => Aujourdhui.AddDays(jours).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private readonly List<(HttpMethod Methode, string Url, string? Corps)> _requetes = [];

    public DelegationsAbsencesTests()
    {
        CultureInfo.CurrentUICulture = CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-MA");
        Services.AddLocalization();
        Services.AddLogging();
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    private void Preparer(Func<HttpRequestMessage, string?, HttpResponseMessage>? surcharge = null, params string[] roles)
    {
        var identite = new ClaimsIdentity([new Claim(ClaimTypes.Name, "M001"), new Claim(ClaimTypes.NameIdentifier, Moi.ToString()),
            .. roles.Select(r => new Claim(ClaimTypes.Role, r))], "test");
        Services.RemoveAll<IAuthorizationService>();
        Services.AddAuthorizationCore(Politiques.Enregistrer);
        Services.AddCascadingAuthenticationState();
        Services.AddSingleton<AuthenticationStateProvider>(new Fournisseur(new ClaimsPrincipal(identite)));
        Services.AddSingleton<ChargementService>();
        Services.AddSingleton<NotificationUiService>();
        Services.AddSingleton<GestionnaireErreursUi>();
        Services.AddSingleton<UtilisateurCourantState>();
        Services.AddSingleton<Gprojet.Front.Services.FavorisNavigationService>();
        Services.AddSingleton<Gprojet.Front.Services.PwaService>();
        Services.AddSingleton<Gprojet.Front.Services.ParcoursAccueilService>();
        Services.AddSingleton(new BffApiClient(new HttpClient { BaseAddress = new Uri("http://localhost/") }));
        Services.AddSingleton(new OrganisationApiClient(new HttpClient(new Simule((r, corps) =>
        {
            _requetes.Add((r.Method, r.RequestUri!.PathAndQuery, corps));
            return surcharge?.Invoke(r, corps) ?? Reponse(r);
        }))
        { BaseAddress = new Uri("http://localhost/") }));
        Services.AddSingleton<OrganisationService>();
        Services.AddSingleton<DelegationsState>();
        Services.AjouterChronometreVide();
    }

    private static HttpResponseMessage Json<T>(T corps) => new(HttpStatusCode.OK) { Content = JsonContent.Create(corps) };

    private static HttpResponseMessage Probleme(HttpStatusCode statut, string detail) =>
        new(statut) { Content = JsonContent.Create(new { title = "x", detail }, options: null, mediaType: new("application/problem+json")) };

    private static HttpResponseMessage Reponse(HttpRequestMessage r) => r.RequestUri!.AbsolutePath switch
    {
        "/api/organisation/entites" => Json(new[] { Division }),
        "/api/organisation/agents" => Json(new PageDto<AgentDto>([Agent], 1, 1, 200)),
        "/api/organisation/delegations" when r.Method == HttpMethod.Get => Json(Array.Empty<DelegationDto>()),
        "/api/organisation/absences" when r.Method == HttpMethod.Get => Json(Array.Empty<AbsenceDto>()),
        "/api/organisation/jours-feries" when r.Method == HttpMethod.Get => Json(new[] { new JourFerieDto(Guid.NewGuid(), new DateOnly(DateTime.Today.Year, 1, 1), "Nouvel an", 1) }),
        _ => new HttpResponseMessage(HttpStatusCode.NoContent),
    };

    private IRenderedComponent<MainLayout> RendreLayout(params string[] roles)
    {
        var cut = Render<MainLayout>(p => p.Add(l => l.Body, "<p>contenu</p>"));
        cut.WaitForState(() => _requetes.Count > 0 || roles.Length == 0 || !roles.Contains(RolesApplication.Delegataire));
        return cut;
    }

    // ---- Bandeau de délégation ----

    [Fact]
    public void Le_bandeau_apparait_avec_une_delegation_active_recue()
    {
        var active = Delegation(Chef, Moi, -2, 10);
        Preparer((r, _) => r.RequestUri!.AbsolutePath == "/api/organisation/delegations" ? Json(new[] { active }) : Reponse(r), RolesApplication.Delegataire);

        var cut = RendreLayout(RolesApplication.Delegataire);

        cut.WaitForAssertion(() => cut.Find(".bandeau-delegation").TextContent.Should()
            .Contain($"Vous agissez par délégation de Karim Alami (Division études, jusqu'au {active.DateFin:d})"));
        cut.Find(".bandeau-delegation").GetAttribute("aria-labelledby").Should().Be("bandeau-delegation-titre");
    }

    [Fact]
    public void Plusieurs_delegations_sont_listees_de_facon_compacte()
    {
        Preparer((r, _) => r.RequestUri!.AbsolutePath == "/api/organisation/delegations"
            ? Json(new[] { Delegation(Chef, Moi, -2, 10), Delegation(Guid.NewGuid(), Moi, 0, 3, "Nadia Berrada") }) : Reponse(r), RolesApplication.Delegataire);

        var cut = RendreLayout(RolesApplication.Delegataire);

        cut.WaitForAssertion(() => cut.FindAll(".bandeau-delegation li").Should().HaveCount(2));
    }

    [Fact]
    public void Le_bandeau_est_absent_sans_delegation_active_recue()
    {
        // Donnée par moi, échue, à venir, ou reçue par un autre : aucune ne justifie le bandeau.
        Preparer((r, _) => r.RequestUri!.AbsolutePath == "/api/organisation/delegations"
            ? Json(new[] { Delegation(Moi, Chef, -2, 10), Delegation(Chef, Moi, -9, -1), Delegation(Chef, Moi, 3, 9), Delegation(Chef, Guid.NewGuid(), -1, 5) }) : Reponse(r),
            RolesApplication.Delegataire);

        var cut = RendreLayout(RolesApplication.Delegataire);

        cut.WaitForAssertion(() => _requetes.Should().Contain(q => q.Url == "/api/organisation/delegations"));
        cut.FindAll(".bandeau-delegation").Should().BeEmpty();
    }

    [Fact]
    public void Sans_le_role_delegataire_le_bandeau_n_appelle_pas_l_api()
    {
        Preparer(roles: RolesApplication.ResponsableEntite);

        var cut = RendreLayout();

        cut.FindAll(".bandeau-delegation").Should().BeEmpty();
        _requetes.Should().BeEmpty();
    }

    [Fact]
    public void Le_menu_delegations_est_reserve_aux_chefs_et_delegataires()
    {
        Preparer();
        RendreLayout().FindAll("a[href='organisation/delegations']").Should().BeEmpty();
    }

    [Fact]
    public void Le_menu_delegations_est_visible_pour_un_delegataire()
    {
        Preparer(roles: RolesApplication.Delegataire);
        RendreLayout(RolesApplication.Delegataire).Find("a[href='organisation/delegations']").TextContent.Trim().Should().Be("Délégations");
    }

    // ---- Page délégations ----

    [Fact]
    public void La_page_delegations_separe_donnees_et_recues_avec_etats_vides()
    {
        Preparer(roles: RolesApplication.ResponsableEntite);

        var cut = Render<Delegations>();

        cut.Find("[aria-labelledby=del-donnees] .empty-state").TextContent.Should().Contain("Vous n'avez accordé aucune délégation.");
        cut.Find("[aria-labelledby=del-recues] .empty-state").TextContent.Should().Contain("Vous n'avez reçu aucune délégation.");
    }

    [Fact]
    public void La_page_delegations_liste_les_delegations_et_propose_la_revocation_avec_confirmation()
    {
        var donnee = Delegation(Moi, IdAgent, -1, 5);
        Preparer((r, _) => r.RequestUri!.AbsolutePath == "/api/organisation/delegations" && r.Method == HttpMethod.Get ? Json(new[] { donnee, Delegation(Chef, Moi, -1, 5) }) : Reponse(r),
            RolesApplication.ResponsableEntite);
        var cut = Render<Delegations>();

        cut.Find("[aria-labelledby=del-donnees] tbody th").TextContent.Should().Be("Sara Idrissi");
        cut.Find("[aria-labelledby=del-recues] tbody th").TextContent.Should().Be("Karim Alami");
        cut.Find("[aria-labelledby=del-donnees] tbody button").Click();
        _requetes.Should().NotContain(q => q.Methode == HttpMethod.Delete);
        cut.Find("[role=dialog] .primary").Click();

        _requetes.Should().Contain(q => q.Methode == HttpMethod.Delete && q.Url == $"/api/organisation/delegations/{donnee.Id}");
    }

    [Fact]
    public void La_page_delegations_en_erreur_propose_de_reessayer()
    {
        Preparer((r, _) => r.RequestUri!.AbsolutePath == "/api/organisation/delegations" ? new HttpResponseMessage(HttpStatusCode.Forbidden) : Reponse(r), RolesApplication.ResponsableEntite);

        var cut = Render<Delegations>();

        cut.Find("[role=alert] .title").TextContent.Should().Be("Impossible de charger les délégations");
        cut.Find("[role=alert] button").TextContent.Should().Be("Réessayer");
    }

    [Fact]
    public void Une_delegation_dont_la_fin_precede_le_debut_est_refusee_avec_le_message_partage()
    {
        Preparer(roles: RolesApplication.ResponsableEntite);
        var cut = Render<Delegations>();
        cut.Find("[aria-labelledby=del-donnees] .card-header button").Click();

        cut.Find("#del-delegataire").Change(IdAgent.ToString());
        cut.Find("#del-debut").Change(Iso(5));
        cut.Find("#del-fin").Change(Iso(1));
        cut.Find("form").Submit();

        cut.Find("#del-fin").ParentElement!.QuerySelector(".validation-message")!.TextContent.Should().Be(MessageDates);
        _requetes.Should().NotContain(q => q.Methode == HttpMethod.Post);
    }

    [Fact]
    public void Une_delegation_sans_droit_est_refusee_et_une_valide_est_envoyee()
    {
        Preparer((r, _) => r.Method == HttpMethod.Post ? Json(Delegation(Moi, IdAgent, 0, 3)) : Reponse(r), RolesApplication.ResponsableEntite);
        var cut = Render<Delegations>();
        cut.Find("[aria-labelledby=del-donnees] .card-header button").Click();
        cut.Find("#del-delegataire").Change(IdAgent.ToString());
        cut.Find("#del-fin").Change(Iso(3));

        cut.Find("form").Submit();
        cut.Find(".droits-groupe .validation-message").TextContent.Should().Be("Une délégation accorde au moins un droit.");
        _requetes.Should().NotContain(q => q.Methode == HttpMethod.Post);

        cut.FindAll(".droits-groupe input")[0].Change(true);
        cut.Find("form").Submit();

        var envoi = _requetes.Single(q => q.Methode == HttpMethod.Post);
        envoi.Corps.Should().Contain(IdAgent.ToString()).And.Contain(IdDivision.ToString()).And.Contain("\"peutCreerProjet\":true");
    }

    [Fact]
    public void Le_bouton_nouvelle_delegation_est_masque_sans_politique_administration()
    {
        Preparer(roles: RolesApplication.Delegataire);

        var cut = Render<Delegations>();

        cut.FindAll("[aria-labelledby=del-donnees] .card-header button").Should().BeEmpty();
    }

    // ---- Page absences ----

    [Fact]
    public void Une_absence_dont_la_fin_precede_le_debut_est_refusee_avec_le_message_partage()
    {
        Preparer();
        var cut = Render<Absences>();
        cut.Find(".card-header button").Click();

        cut.Find("#abs-debut").Change(Iso(5));
        cut.Find("#abs-fin").Change(Iso(1));
        cut.Find("form").Submit();

        cut.Find("#abs-fin").ParentElement!.QuerySelector(".validation-message")!.TextContent.Should().Be(MessageDates);
        _requetes.Should().NotContain(q => q.Methode == HttpMethod.Post);
    }

    [Fact]
    public void Une_demi_journee_sur_plusieurs_jours_est_refusee_et_une_absence_valide_est_envoyee_sans_agent()
    {
        Preparer((r, _) => r.Method == HttpMethod.Post ? Json(new AbsenceDto(Guid.NewGuid(), Moi, Aujourdhui, Aujourdhui, TypeAbsenceDto.Maladie, false, null, 1)) : Reponse(r));
        var cut = Render<Absences>();
        cut.Find(".card-header button").Click();
        cut.Find("#abs-type").Change(TypeAbsenceDto.Maladie.ToString());
        cut.Find("#abs-fin").Change(Iso(2));
        cut.Find("[role=dialog] input[type=checkbox]").Change(true);

        cut.Find("form").Submit();
        cut.Find("[role=dialog]").TextContent.Should().Contain("Une demi-journée porte sur une seule journée.");

        cut.Find("[role=dialog] input[type=checkbox]").Change(false);
        cut.Find("form").Submit();

        var envoi = _requetes.Single(q => q.Methode == HttpMethod.Post);
        envoi.Corps.Should().Contain("\"agentId\":null").And.Contain("\"type\":\"Maladie\"");
    }

    [Fact]
    public void Le_selecteur_d_agent_est_reserve_aux_chefs_et_charge_les_absences_de_l_agent_choisi()
    {
        Preparer(roles: RolesApplication.ResponsableEntite);
        var cut = Render<Absences>();

        cut.FindAll("#abs-agent option").Select(o => o.TextContent).Should().Equal("Mes absences", "Sara Idrissi (M002)");
        cut.Find("#abs-agent").Change(IdAgent.ToString());

        _requetes.Last(q => q.Url.StartsWith("/api/organisation/absences?", StringComparison.Ordinal)).Url.Should().Contain($"agentId={IdAgent}");
    }

    [Fact]
    public void Un_simple_agent_n_a_pas_de_selecteur_et_voit_l_etat_vide()
    {
        Preparer();

        var cut = Render<Absences>();

        cut.FindAll("#abs-agent").Should().BeEmpty();
        cut.Find(".empty-state .title").TextContent.Should().Be("Aucune absence enregistrée cette année.");
        _requetes.Last(q => q.Url.StartsWith("/api/organisation/absences?", StringComparison.Ordinal)).Url.Should().Contain($"agentId={Moi}");
    }

    [Fact]
    public void Le_chevauchement_est_affiche_dans_le_dialogue()
    {
        Preparer((r, _) => r.Method == HttpMethod.Post ? Probleme(HttpStatusCode.Conflict, "Cette absence chevauche une absence existante.") : Reponse(r));
        var cut = Render<Absences>();
        cut.Find(".card-header button").Click();

        cut.Find("form").Submit();

        cut.Find("[role=dialog] [role=alert]").TextContent.Should().Be("Cette absence chevauche une absence existante.");
    }

    [Fact]
    public void Les_absences_en_erreur_affichent_le_message()
    {
        Preparer((r, _) => r.RequestUri!.AbsolutePath == "/api/organisation/absences" ? new HttpResponseMessage(HttpStatusCode.InternalServerError) : Reponse(r));

        var cut = Render<Absences>();

        cut.Find("[role=alert] .title").TextContent.Should().Be("Impossible de charger les absences");
    }

    // ---- Page jours fériés ----

    [Fact]
    public void Les_actions_jours_feries_sont_masquees_sans_politique_administration()
    {
        Preparer();

        var cut = Render<JoursFeries>();

        cut.Find("tbody th").TextContent.Should().NotBeNullOrWhiteSpace();
        cut.Find("tbody td").TextContent.Should().Be("Nouvel an");
        cut.FindAll("tbody button").Should().BeEmpty();
        cut.FindAll(".card-header button").Should().BeEmpty();
    }

    [Fact]
    public void Les_actions_jours_feries_sont_visibles_pour_l_administration_et_la_suppression_est_confirmee()
    {
        Preparer(roles: RolesApplication.ResponsableEntite);
        var cut = Render<JoursFeries>();

        cut.Find(".card-header button").TextContent.Should().Contain("Ajouter un jour férié");
        cut.Find("tbody button").Click();
        _requetes.Should().NotContain(q => q.Methode == HttpMethod.Delete);
        cut.Find("[role=dialog] .primary").Click();

        _requetes.Should().Contain(q => q.Methode == HttpMethod.Delete && q.Url.StartsWith("/api/organisation/jours-feries/", StringComparison.Ordinal));
    }

    [Fact]
    public void Un_jour_ferie_sans_libelle_est_refuse_et_un_doublon_affiche_le_detail_serveur()
    {
        Preparer((r, _) => r.Method == HttpMethod.Post ? Probleme(HttpStatusCode.Conflict, "Ce jour férié existe déjà.") : Reponse(r), RolesApplication.ResponsableEntite);
        var cut = Render<JoursFeries>();
        cut.Find(".card-header button").Click();

        cut.Find("form").Submit();
        cut.Find("#jf-libelle").ParentElement!.QuerySelector(".validation-message").Should().NotBeNull();
        _requetes.Should().NotContain(q => q.Methode == HttpMethod.Post);

        cut.Find("#jf-libelle").Change("Fête du Trône");
        cut.Find("form").Submit();

        cut.Find("[role=dialog] [role=alert]").TextContent.Should().Be("Ce jour férié existe déjà.");
    }

    [Fact]
    public void Les_jours_feries_vides_affichent_l_etat_vide()
    {
        Preparer((r, _) => r.RequestUri!.AbsolutePath == "/api/organisation/jours-feries" ? Json(Array.Empty<JourFerieDto>()) : Reponse(r));

        Render<JoursFeries>().Find(".empty-state .title").TextContent.Should().Be("Aucun jour férié défini pour cette année.");
    }

    [Fact]
    public void Les_jours_feries_en_erreur_affichent_le_message()
    {
        Preparer((r, _) => r.RequestUri!.AbsolutePath == "/api/organisation/jours-feries" ? new HttpResponseMessage(HttpStatusCode.InternalServerError) : Reponse(r));

        Render<JoursFeries>().Find("[role=alert] .title").TextContent.Should().Be("Impossible de charger les jours fériés");
    }
}
