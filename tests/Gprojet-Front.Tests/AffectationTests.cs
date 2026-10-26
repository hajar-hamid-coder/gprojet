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
using Gprojet.Front.Pages.Projets;
using Gprojet.Front.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Gprojet.Front.Tests;

[Trait("Category", "Projets")]
public sealed class AffectationTests : BunitContext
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
    private static readonly Guid D1 = Guid.NewGuid();
    private static readonly Guid V1 = Guid.NewGuid();
    private static readonly Guid V2 = Guid.NewGuid();
    private static readonly Guid S1 = Guid.NewGuid();
    private static readonly Guid S2 = Guid.NewGuid();
    private static readonly Guid V3Inactive = Guid.NewGuid();
    private static readonly Guid TypeId = Guid.NewGuid();
    private static readonly DateTimeOffset T0 = new(2026, 3, 1, 9, 0, 0, TimeSpan.Zero);

    private readonly List<(HttpMethod Methode, string Url, string? Corps)> _requetes = [];

    public AffectationTests()
    {
        CultureInfo.CurrentUICulture = CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-MA");
        Services.AddLocalization();
        Services.AddLogging();
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    private static AffectationDto Aff(string source, string cible, StatutDAffectation statut, DateTimeOffset date, DateTimeOffset? reponse = null, bool active = false, string? motif = null) =>
        new(Guid.NewGuid(), ProjetId, null, Guid.NewGuid(), source, Guid.NewGuid(), cible, NiveauOrganigramme.Division, statut, null, null, null,
            Guid.NewGuid(), date, null, reponse, motif, active, "Amina Alaoui", reponse is null ? null : "Omar Idrissi");

    private static EntiteOrganisationnelleDto Entite(Guid id, string libelle, NiveauOrganigramme niveau, Guid? parent, bool actif = true) =>
        new(id, libelle, libelle, null, niveau, parent, null, "x", actif, null, 0, 1);

    private static HttpResponseMessage Json<T>(T corps, HttpStatusCode statut = HttpStatusCode.OK) => new(statut) { Content = JsonContent.Create(corps) };

    private static ProjetResumeDto Resume(string code, Guid? porteuse = null) => new(Guid.NewGuid(), code, "Projet " + code, TypeId, PrioriteProjet.Normale,
        StatutDeProjet.EnAffectation, MeteoProjet.Vert, D1, porteuse, null, null, null, 0m);

    private void Preparer(Func<HttpRequestMessage, string?, HttpResponseMessage> reponse, params string[] roles)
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
            return reponse(r, corps);
        }))
        { BaseAddress = new Uri("http://localhost/") };
        Services.AddSingleton(new ProjetsApiClient(Client()));
        Services.AddSingleton(new TypesProjetApiClient(Client()));
        Services.AddSingleton(new OrganisationApiClient(Client()));
        Services.AddSingleton<ProjetsService>();
        Services.AddSingleton<TypesProjetService>();
        Services.AddSingleton<OrganisationService>();
    }

    private static HttpResponseMessage Organigramme(HttpRequestMessage r) => r.RequestUri!.AbsolutePath switch
    {
        "/api/organisation/entites" => Json(new[]
        {
            Entite(D1, "Direction", NiveauOrganigramme.Direction, null),
            Entite(V1, "Division 1", NiveauOrganigramme.Division, D1),
            Entite(V2, "Division 2", NiveauOrganigramme.Division, D1),
            Entite(V3Inactive, "Division fermée", NiveauOrganigramme.Division, D1, actif: false),
            Entite(S1, "Service 1", NiveauOrganigramme.Service, V1), // petit-enfant de D1 : jamais proposé
        }),
        _ => new HttpResponseMessage(HttpStatusCode.NoContent),
    };

    [Fact]
    public void Le_renvoi_exige_un_motif_vide_et_blanc_refuses_sans_appel_API()
    {
        var enAttente = Aff("Direction", "Division 1", StatutDAffectation.EnAttente, T0, active: true);
        Preparer((r, _) => Json(enAttente), RolesApplication.DroitAffecterService);
        var cut = Render<ActionsAffectation>(p => p.Add(a => a.ProjetId, ProjetId).Add(a => a.EnAttente, enAttente));

        cut.Find($"#aff-{ProjetId:N}-renvoyer").Click();
        foreach (var saisie in new[] { "", "   " })
        {
            cut.Find("#aff-motif-renvoi").Change(saisie);
            cut.Find("form").Submit();
            cut.WaitForAssertion(() => cut.Find(".validation-message").TextContent.Should().Contain("motif"));
            _requetes.Should().BeEmpty("un motif vide ou blanc ne part jamais vers l'API");
        }

        cut.Find("#aff-motif-renvoi").Change("  Hors périmètre  ");
        cut.Find("form").Submit();

        cut.WaitForAssertion(() => _requetes.Should().ContainSingle());
        var (methode, url, corps) = _requetes[0];
        methode.Should().Be(HttpMethod.Post);
        url.Should().Be($"/api/projets/{ProjetId}/affectations/{enAttente.Id}/renvoi");
        System.Text.Json.JsonDocument.Parse(corps!).RootElement.GetProperty("motif").GetString().Should().Be("Hors périmètre");
    }

    [Fact]
    public void Le_renvoi_affiche_le_detail_ProblemDetails_d_un_conflit()
    {
        var enAttente = Aff("Direction", "Division 1", StatutDAffectation.EnAttente, T0, active: true);
        Preparer((_, _) => new HttpResponseMessage(HttpStatusCode.Conflict)
        {
            Content = new StringContent("""{"title":"Conflit","detail":"Cette affectation n'est plus en attente de réponse."}""", System.Text.Encoding.UTF8, "application/problem+json"),
        }, RolesApplication.DroitAffecterService);
        var cut = Render<ActionsAffectation>(p => p.Add(a => a.ProjetId, ProjetId).Add(a => a.EnAttente, enAttente));

        cut.Find($"#aff-{ProjetId:N}-accepter").Click();
        cut.Find(".dialogue .toolbar-btn.primary").Click();

        cut.WaitForAssertion(() => cut.Find(".message-erreur").TextContent.Should().Contain("n'est plus en attente"));
    }

    [Fact]
    public void Les_actions_dependent_du_role_et_du_statut()
    {
        var enAttente = Aff("Direction", "Division 1", StatutDAffectation.EnAttente, T0, active: true);
        Preparer((r, _) => Organigramme(r));

        var agent = Render<ActionsAffectation>(p => p.Add(a => a.ProjetId, ProjetId).Add(a => a.EnAttente, enAttente));
        agent.FindAll("button").Should().BeEmpty("sans droit d'affecter, aucune action");
    }

    [Fact]
    public void La_frise_affiche_les_etapes_dans_l_ordre_chronologique_meme_si_l_API_les_renvoie_dans_le_desordre()
    {
        var premiere = Aff("Direction", "Division 1", StatutDAffectation.Acceptee, T0, T0.AddHours(2));
        var deuxieme = Aff("Division 1", "Service 1", StatutDAffectation.Renvoyee, T0.AddDays(1), T0.AddDays(2), motif: "Charge saturée");
        var troisieme = Aff("Division 1", "Service 2", StatutDAffectation.EnAttente, T0.AddDays(3), active: true);

        var cut = Render<FriseAffectations>(p => p.Add(f => f.Affectations, [troisieme, premiere, deuxieme]));

        cut.FindAll(".frise-etape").Select(e => e.QuerySelector(".frise-titre strong:last-of-type")!.TextContent)
            .Should().Equal("Division 1", "Service 1", "Service 2");
        cut.FindAll(".frise-etape").Should().HaveCount(3);
        cut.FindAll(".frise-etape")[1].TextContent.Should().Contain("Charge saturée").And.Contain("Amina Alaoui").And.Contain("Omar Idrissi");
        cut.FindAll(".frise-etape.active").Should().ContainSingle();
    }

    [Fact]
    public void L_onglet_Affectation_de_la_fiche_trie_la_chaine_et_propose_les_actions_au_chef()
    {
        var ancienne = Aff("Direction", "Division 1", StatutDAffectation.Acceptee, T0, T0.AddHours(1));
        var enAttente = Aff("Division 1", "Service 1", StatutDAffectation.EnAttente, T0.AddDays(1), active: true);
        var fiche = new ProjetDto(ProjetId, "PRJ-001", "Portail", null, null, null, TypeId, PrioriteProjet.Normale, StatutDeProjet.EnAffectation,
            ClassificationProjet.Interne, Guid.NewGuid(), D1, V1, null, null, null, [], 1);
        Preparer((r, _) => r.RequestUri!.AbsolutePath switch
        {
            var p when p == $"/api/projets/{ProjetId}" => Json(fiche),
            var p when p.EndsWith("/affectations", StringComparison.Ordinal) => Json(new[] { enAttente, ancienne }),
            "/api/projets/types-projet" => Json(Array.Empty<TypeProjetDto>()),
            _ => Organigramme(r),
        }, RolesApplication.DroitAffecterService);
        var cut = Render<FicheProjet>(p => p.Add(f => f.ProjetId, ProjetId));

        cut.WaitForElement("#fp-onglet-affectation").Click();

        cut.WaitForElement(".frise");
        cut.FindAll(".frise-etape").Select(e => e.QuerySelector(".frise-titre strong")!.TextContent)
            .Should().Equal("Direction", "Division 1");
        cut.Find($"#aff-{ProjetId:N}-accepter").Should().NotBeNull();
        cut.FindAll($"#aff-{ProjetId:N}-affecter").Should().BeEmpty("une affectation est en attente : pas de nouvelle affectation");
    }

    [Fact]
    public void La_file_vide_affiche_les_deux_etats_vides()
    {
        Preparer((r, _) => r.RequestUri!.AbsolutePath == "/api/projets/a-affecter" ? Json(new FileAffectationDto([], [])) : Organigramme(r),
            RolesApplication.DroitAffecterDivision);

        var cut = Render<AAffecter>();

        cut.WaitForElement(".empty-state");
        cut.FindAll(".empty-state").Should().HaveCount(2);
        cut.FindAll("table").Should().BeEmpty();
    }

    [Fact]
    public void La_file_avec_elements_liste_les_projets_a_accepter_et_a_affecter()
    {
        var aff = Aff("Direction", "Division 1", StatutDAffectation.EnAttente, T0, active: true);
        var file = new FileAffectationDto(
            [new ProjetAAffecterDto(Resume("PRJ-010"), aff)],
            [new ProjetAAffecterDto(Resume("PRJ-020", V1), null), new ProjetAAffecterDto(Resume("PRJ-021", V1), null)]);
        Preparer((r, _) => r.RequestUri!.AbsolutePath == "/api/projets/a-affecter" ? Json(file) : Organigramme(r), RolesApplication.DroitAffecterService);

        var cut = Render<AAffecter>();

        cut.WaitForElement("table");
        var tables = cut.FindAll("table");
        tables.Should().HaveCount(2);
        tables[0].QuerySelectorAll("tbody tr").Should().ContainSingle().Which.TextContent.Should().Contain("PRJ-010").And.Contain("Direction");
        tables[1].QuerySelectorAll("tbody tr").Should().HaveCount(2);
        cut.FindAll("h2").Select(h => h.TextContent).Should().Equal("À accepter (1)", "À affecter (2)");
    }

    [Fact]
    public void La_file_en_erreur_propose_de_reessayer()
    {
        Preparer((r, _) => r.RequestUri!.AbsolutePath == "/api/projets/a-affecter" ? new HttpResponseMessage(HttpStatusCode.InternalServerError) : Organigramme(r),
            RolesApplication.DroitAffecterDivision);

        var cut = Render<AAffecter>();

        cut.WaitForElement(".empty-state[role=alert]");
        cut.Find(".empty-state button").TextContent.Should().Contain("Réessayer");
    }

    [Fact]
    public void Le_dialogue_d_affectation_ne_propose_que_les_sous_entites_directes_actives()
    {
        Preparer((r, _) => r.RequestUri!.AbsolutePath == "/api/organisation/entites" ? Organigramme(r) : Json(Aff("Direction", "Division 1", StatutDAffectation.EnAttente, T0, active: true)),
            RolesApplication.DroitAffecterDivision);
        var cut = Render<ActionsAffectation>(p => p.Add(a => a.ProjetId, ProjetId).Add(a => a.SourceAffecter, D1));

        cut.Find($"#aff-{ProjetId:N}-affecter").Click();

        cut.WaitForElement("#aff-cible");
        cut.FindAll("#aff-cible option").Where(o => !string.IsNullOrEmpty(o.GetAttribute("value"))).Select(o => o.TextContent)
            .Should().Equal("Division 1", "Division 2");
    }

    [Fact]
    public void Affecter_envoie_la_cible_les_instructions_l_echeance_et_la_charge()
    {
        var recu = Aff("Direction", "Division 1", StatutDAffectation.EnAttente, T0, active: true);
        Preparer((r, _) => r.RequestUri!.AbsolutePath == "/api/organisation/entites" ? Organigramme(r) : Json(recu, HttpStatusCode.Created),
            RolesApplication.DroitAffecterDivision);
        var cut = Render<ActionsAffectation>(p => p.Add(a => a.ProjetId, ProjetId).Add(a => a.SourceAffecter, D1));

        cut.Find($"#aff-{ProjetId:N}-affecter").Click();
        cut.WaitForElement("#aff-cible").Change(V2.ToString());
        cut.Find("#aff-instructions").Change("Demarrer vite");
        cut.Find("#aff-charge").Change("12.5");
        cut.Find("form").Submit();

        cut.WaitForAssertion(() => _requetes.Should().Contain(x => x.Methode == HttpMethod.Post));
        var post = _requetes.Single(x => x.Methode == HttpMethod.Post);
        post.Url.Should().Be($"/api/projets/{ProjetId}/affectations");
        post.Corps.Should().Contain(V2.ToString()).And.Contain("Demarrer vite").And.Contain("12.5");
    }
}
