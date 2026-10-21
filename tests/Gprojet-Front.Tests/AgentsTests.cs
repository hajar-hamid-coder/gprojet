using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using Bunit;
using FluentAssertions;
using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Contracts.Organisation;
using Gprojet.Front.Api;
using Gprojet.Front.Auth;
using Gprojet.Front.Components;
using Gprojet.Front.Pages.Organisation;
using Gprojet.Front.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Gprojet.Front.Tests;

[Trait("Category", "Agents")]
public sealed class AgentsTests : BunitContext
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

    private static readonly Guid IdD = Guid.NewGuid(), IdV = Guid.NewGuid(), IdS = Guid.NewGuid(), IdAgent = Guid.NewGuid(), IdComp = Guid.NewGuid(), IdComp2 = Guid.NewGuid();
    private const uint VersionAgent = 7;

    private static readonly EntiteOrganisationnelleDto Direction =
        new(IdD, "D1", "Direction des systèmes", "DSI", NiveauOrganigramme.Direction, null, null, "d", true, null, 3, 1);

    private static readonly EntiteOrganisationnelleDto Division =
        new(IdV, "V1", "Division études", null, NiveauOrganigramme.Division, IdD, null, "d.v", true, null, 5, 1);

    private static readonly EntiteOrganisationnelleDto Service =
        new(IdS, "S1", "Service développement", "SD", NiveauOrganigramme.Service, IdV, null, "d.v.s", true, null, 8, 1);

    private static readonly AgentDto Agent = new(IdAgent, "M001", "Alami", "Karim", "k@hcp.ma", null, IdS, "S1", Guid.NewGuid(), "Analyste", 40m, true,
        [new AgentCompetenceDto(IdComp, "CS", "C#", 4)], VersionAgent);

    private readonly List<(HttpMethod Methode, string Url, string? Corps)> _requetes = [];

    public AgentsTests()
    {
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("fr-MA");
        Services.AddLocalization();
        Services.AddLogging();
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    private void Preparer(Func<HttpRequestMessage, string?, HttpResponseMessage>? surcharge = null, params string[] roles)
    {
        var identite = roles.Length == 0
            ? new ClaimsIdentity([new Claim(ClaimTypes.Name, "agent")], "test")
            : new ClaimsIdentity([new Claim(ClaimTypes.Name, "chef"), .. roles.Select(r => new Claim(ClaimTypes.Role, r))], "test");
        Services.RemoveAll<IAuthorizationService>();
        Services.AddAuthorizationCore(Politiques.Enregistrer);
        Services.AddCascadingAuthenticationState();
        Services.AddSingleton<AuthenticationStateProvider>(new Fournisseur(new ClaimsPrincipal(identite)));
        Services.AddSingleton<ChargementService>();
        Services.AddSingleton<NotificationUiService>();
        Services.AddSingleton<GestionnaireErreursUi>();
        Services.AddSingleton(new OrganisationApiClient(new HttpClient(new Simule((r, corps) =>
        {
            _requetes.Add((r.Method, r.RequestUri!.PathAndQuery, corps));
            return surcharge?.Invoke(r, corps) ?? Reponse(r);
        }))
        { BaseAddress = new Uri("http://localhost/") }));
        Services.AddSingleton<OrganisationService>();
    }

    private static HttpResponseMessage Json<T>(T corps) => new(HttpStatusCode.OK) { Content = JsonContent.Create(corps) };

    private static HttpResponseMessage Probleme(HttpStatusCode statut, string detail) =>
        new(statut) { Content = JsonContent.Create(new { title = "x", detail }, options: null, mediaType: new("application/problem+json")) };

    private static HttpResponseMessage Reponse(HttpRequestMessage r)
    {
        var chemin = r.RequestUri!.AbsolutePath;
        return chemin switch
        {
            "/api/organisation/entites" => Json(new[] { Direction, Division, Service }),
            "/api/organisation/agents" => Json(new PageDto<AgentDto>([Agent], 1, 1, 25)),
            "/api/organisation/competences" => Json(new[] { new CompetenceDto(IdComp, "CS", "C#", null), new CompetenceDto(IdComp2, "JV", "Java", null) }),
            var c when c.EndsWith("/rattachements", StringComparison.Ordinal) => Json(new[]
            {
                new RattachementDto(Guid.NewGuid(), IdV, "V1", "Division études", new DateOnly(2020, 1, 1), new DateOnly(2022, 6, 30), "Recrutement"),
                new RattachementDto(Guid.NewGuid(), IdS, "S1", "Service développement", new DateOnly(2022, 7, 1), null, "Mutation"),
                new RattachementDto(Guid.NewGuid(), IdD, "D1", "Direction des systèmes", new DateOnly(2018, 3, 1), new DateOnly(2019, 12, 31), null),
            }),
            "/api/organisation/absences" => Json(new[]
            {
                new AbsenceDto(Guid.NewGuid(), IdAgent, new DateOnly(2026, 8, 3), new DateOnly(2026, 8, 7), TypeAbsenceDto.Conge, false, "Été", 1),
            }),
            var c when c.StartsWith("/api/organisation/agents/", StringComparison.Ordinal) => Json(Agent),
            _ => new HttpResponseMessage(HttpStatusCode.NotFound),
        };
    }

    private IRenderedComponent<FicheAgent> RendreFiche() => Render<FicheAgent>(p => p.Add(f => f.Id, IdAgent));

    [Fact]
    public void Le_filtre_par_entite_transmet_entiteId_au_service()
    {
        Preparer(roles: RolesApplication.Directeur);
        var cut = Render<ListeAgents>();

        cut.Find("#f-entite").Change(IdV.ToString());
        cut.Find("form").Submit();

        _requetes.Last(r => r.Url.StartsWith("/api/organisation/agents?", StringComparison.Ordinal)).Url.Should().Contain($"entiteId={IdV}").And.Contain("page=1");
        cut.Find("tbody th").TextContent.Should().Be("M001");
        cut.Find("caption").TextContent.Should().Contain("1 agent(s)");
        cut.Find("tbody a").GetAttribute("href").Should().Be($"organisation/agents/{IdAgent}");
    }

    [Fact]
    public void La_liste_sans_resultat_affiche_un_etat_vide()
    {
        Preparer((r, _) => r.RequestUri!.AbsolutePath == "/api/organisation/agents"
            ? Json(new PageDto<AgentDto>([], 0, 1, 25)) : Reponse(r), RolesApplication.Directeur);

        var cut = Render<ListeAgents>();

        cut.Find(".empty-state .title").TextContent.Should().Be("Aucun agent trouvé");
        cut.FindAll("table").Should().BeEmpty();
    }

    [Fact]
    public void La_liste_en_erreur_affiche_le_message_et_permet_de_reessayer()
    {
        Preparer((r, _) => r.RequestUri!.AbsolutePath == "/api/organisation/agents"
            ? new HttpResponseMessage(HttpStatusCode.Forbidden) : Reponse(r), RolesApplication.Directeur);

        var cut = Render<ListeAgents>();

        cut.Find("[role=alert] .title").TextContent.Should().Be("Impossible de charger les agents");
        cut.Find("[role=alert] button").TextContent.Should().Be("Réessayer");
    }

    [Fact]
    public void Le_niveau_minimum_n_est_envoye_qu_avec_une_competence()
    {
        Preparer(roles: RolesApplication.Directeur);
        var cut = Render<ListeAgents>();
        cut.Find("#f-niveau").HasAttribute("disabled").Should().BeTrue();

        cut.FindAll("#f-competence option").Select(o => o.TextContent).Should().Equal("Toutes les compétences", "C#", "Java");
        cut.Find("#f-competence").Change(IdComp.ToString());
        cut.Find("#f-niveau").Change("3");
        cut.Find("form").Submit();

        _requetes.Last(r => r.Url.StartsWith("/api/organisation/agents?", StringComparison.Ordinal)).Url.Should().Contain($"competenceId={IdComp}").And.Contain("niveauMin=3");
    }

    [Fact]
    public void L_historique_des_rattachements_est_decroissant_avec_le_rattachement_ouvert_identifie()
    {
        Preparer(roles: RolesApplication.Directeur);

        var cut = RendreFiche();

        var lignes = cut.FindAll("section[aria-labelledby=ag-rattachements] tbody tr");
        lignes.Select(l => l.QuerySelector("th")!.TextContent).Should().Equal("Service développement (S1)", "Division études (V1)", "Direction des systèmes (D1)");
        lignes[0].GetAttribute("aria-current").Should().Be("true");
        lignes[0].TextContent.Should().Contain("En cours");
        lignes[1].HasAttribute("aria-current").Should().BeFalse();
        cut.Find("section[aria-labelledby=ag-rattachements] caption").Should().NotBeNull();
        cut.FindAll("section[aria-labelledby=ag-rattachements] thead th").Should().OnlyContain(t => t.GetAttribute("scope") == "col");
    }

    [Fact]
    public void La_fiche_affiche_competences_absences_et_projets_a_venir()
    {
        Preparer(roles: RolesApplication.Directeur);

        var cut = RendreFiche();

        cut.Markup.Should().Contain("Karim Alami").And.Contain("Analyste").And.Contain("Service développement").And.Contain("C#").And.Contain("Congé").And.Contain("Été");
        cut.Markup.Should().Contain("Disponible avec le module Projets");
    }

    [Fact]
    public void Le_dialogue_de_mutation_appelle_le_service_avec_l_agent_la_nouvelle_entite_et_la_version()
    {
        Preparer((r, corps) => r.Method == HttpMethod.Post ? Json(Agent with { EntiteId = IdV, Version = 8 }) : Reponse(r), RolesApplication.Directeur);
        var cut = RendreFiche();

        cut.FindAll("button").First(b => b.TextContent.Trim() == "Muter").Click();
        cut.Find("[role=dialog]").GetAttribute("aria-modal").Should().Be("true");
        cut.FindAll("#muter-entite option").Select(o => o.GetAttribute("value")).Should().NotContain(IdS.ToString()); // entité actuelle exclue
        cut.Find("#muter-entite").Change(IdV.ToString());
        cut.Find("#muter-motif").Change("Réorganisation");
        cut.Find("[role=dialog] form").Submit();

        var post = _requetes.Single(r => r.Methode == HttpMethod.Post);
        post.Url.Should().Be($"/api/organisation/agents/{IdAgent}/muter");
        using var json = JsonDocument.Parse(post.Corps!);
        json.RootElement.GetProperty("nouvelleEntiteId").GetGuid().Should().Be(IdV);
        json.RootElement.GetProperty("version").GetUInt32().Should().Be(VersionAgent);
        json.RootElement.GetProperty("motif").GetString().Should().Be("Réorganisation");
        cut.FindAll("[role=dialog]").Should().BeEmpty(); // fermé après succès
    }

    [Fact]
    public void Le_dialogue_sans_entite_choisie_affiche_l_erreur_de_validation_et_n_appelle_pas_l_api()
    {
        Preparer(roles: RolesApplication.Directeur);
        var cut = RendreFiche();

        cut.FindAll("button").First(b => b.TextContent.Trim() == "Muter").Click();
        cut.Find("[role=dialog] form").Submit();

        cut.Find(".validation-message").Should().NotBeNull();
        _requetes.Should().NotContain(r => r.Methode == HttpMethod.Post);
    }

    [Fact]
    public void Un_conflit_de_mutation_affiche_le_detail_du_serveur_et_garde_le_dialogue_ouvert()
    {
        Preparer((r, _) => r.Method == HttpMethod.Post
            ? Probleme(HttpStatusCode.Conflict, "L'agent a déjà un rattachement ouvert ce jour.") : Reponse(r), RolesApplication.Directeur);
        var cut = RendreFiche();

        cut.FindAll("button").First(b => b.TextContent.Trim() == "Muter").Click();
        cut.Find("#muter-entite").Change(IdV.ToString());
        cut.Find("[role=dialog] form").Submit();

        cut.Find("[role=dialog] .message-erreur").TextContent.Should().Be("L'agent a déjà un rattachement ouvert ce jour.");
    }

    [Fact]
    public void Echap_ferme_le_dialogue()
    {
        Preparer(roles: RolesApplication.Directeur);
        var cut = RendreFiche();
        cut.FindAll("button").First(b => b.TextContent.Trim() == "Muter").Click();

        cut.Find("[role=dialog]").KeyDown(new KeyboardEventArgs { Key = "Escape" });

        cut.FindAll("[role=dialog]").Should().BeEmpty();
        JSInterop.Invocations.Should().Contain(i => i.Identifier == "gpDialogue.ouvrir");
    }

    [Fact]
    public void Un_agent_simple_ne_voit_ni_mutation_ni_edition_des_competences()
    {
        Preparer();

        var cut = RendreFiche();

        cut.Markup.Should().Contain("C#");
        cut.FindAll("button").Should().NotContain(b => b.TextContent.Trim() == "Muter");
        cut.FindAll(".competences-liste select, .competence-ajout").Should().BeEmpty();
    }

    [Fact]
    public void Le_chef_ajoute_une_competence_du_referentiel_pas_encore_portee()
    {
        Preparer(roles: RolesApplication.Directeur);
        var cut = RendreFiche();

        cut.FindAll("#comp-ajout option").Select(o => o.TextContent).Should().Equal("Choisir une compétence", "Java"); // C# déjà portée
        cut.Find("#comp-ajout").Change(IdComp2.ToString());
        cut.Find("#comp-ajout-niveau").Change("2");
        cut.Find(".competence-ajout button").Click();

        var put = _requetes.Single(r => r.Methode == HttpMethod.Put);
        put.Url.Should().Be($"/api/organisation/agents/{IdAgent}/competences/{IdComp2}");
        put.Corps.Should().Contain("2");
    }

    [Fact]
    public void Le_chef_modifie_une_competence_avec_le_niveau_choisi()
    {
        Preparer(roles: RolesApplication.Directeur);
        var cut = RendreFiche();

        cut.Find(".competence-niveau").Change("5");

        var put = _requetes.Single(r => r.Methode == HttpMethod.Put);
        put.Url.Should().Be($"/api/organisation/agents/{IdAgent}/competences/{IdComp}");
        put.Corps.Should().Contain("5");
    }

    [Fact]
    public void Une_fiche_inconnue_affiche_une_erreur()
    {
        Preparer((r, _) => r.RequestUri!.AbsolutePath.StartsWith("/api/organisation/agents/", StringComparison.Ordinal)
            ? new HttpResponseMessage(HttpStatusCode.NotFound) : Reponse(r), RolesApplication.Directeur);

        var cut = RendreFiche();

        cut.Find("[role=alert] .title").TextContent.Should().Be("Impossible de charger la fiche agent");
    }
}
