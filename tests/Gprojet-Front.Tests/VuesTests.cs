using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using Bunit;
using FluentAssertions;
using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Contracts.Organisation;
using Gprojet.Front.Api;
using Gprojet.Front.Pages.Commun;
using Gprojet.Front.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Gprojet.Front.Tests;

[Trait("Category", "Vues")]
public sealed class VuesTests : BunitContext
{
    private sealed class Simule(Func<HttpRequestMessage, string?, HttpResponseMessage> f) : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct) =>
            f(r, r.Content is null ? null : await r.Content.ReadAsStringAsync(ct));
    }

    private static readonly Guid Entite = Guid.NewGuid();
    private static readonly VueDto Mienne = new(Guid.NewGuid(), "Mes critiques", CibleDeVue.Ticket, "priorite >= HAUTE", Entite, "Direction un", "Moi Même", true);
    private static readonly VueDto Partagee = new(Guid.NewGuid(), "Retards équipe", CibleDeVue.Ticket, "date_echeance < AUJOURDHUI", null, null, "Chef Service", false);
    private static readonly LigneVueDto Ligne = new(Guid.NewGuid(), Guid.NewGuid(), "GP-T1", "Corriger la saisie", "EN_COURS", "HAUTE", new DateOnly(2032, 5, 10));

    private readonly List<(HttpMethod Methode, string Url, string? Corps)> _requetes = [];

    public VuesTests()
    {
        CultureInfo.CurrentUICulture = CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-MA");
        Services.AddLocalization();
        Services.AddLogging();
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    private static HttpResponseMessage Json<T>(T corps, HttpStatusCode statut = HttpStatusCode.OK) => new(statut) { Content = JsonContent.Create(corps) };

    private void Preparer(Func<HttpRequestMessage, string?, HttpResponseMessage>? surcharge = null)
    {
        Services.AddSingleton<ChargementService>();
        Services.AddSingleton<NotificationUiService>();
        Services.AddSingleton<GestionnaireErreursUi>();
        var http = new HttpClient(new Simule((r, corps) =>
        {
            _requetes.Add((r.Method, r.RequestUri!.AbsolutePath, corps));
            return surcharge?.Invoke(r, corps) ?? Reponse(r);
        }))
        { BaseAddress = new Uri("http://localhost/") };
        Services.AddSingleton(new VuesApiClient(http));
        Services.AddSingleton(new OrganisationApiClient(http));
        Services.AddSingleton<VuesService>();
        Services.AddSingleton<OrganisationService>();
    }

    private static HttpResponseMessage Reponse(HttpRequestMessage r) => r.RequestUri!.AbsolutePath switch
    {
        "/api/vues" when r.Method == HttpMethod.Get => Json(new[] { Mienne, Partagee }),
        "/api/vues/champs" => Json(new[] { new ChampVueDto("priorite", "ENUM", ["BASSE", "NORMALE", "HAUTE", "CRITIQUE"]), new ChampVueDto("assigne", "AGENT", []) }),
        "/api/vues/analyse" => Json(new AnalyseRequeteDto(true, null, null)),
        "/api/vues/executer" => Json(new[] { Ligne }),
        "/api/organisation/entites" => Json(new[] { new EntiteOrganisationnelleDto(Entite, "D1", "Direction un", null, NiveauOrganigramme.Direction, null, null, "d1", true, null, 3, 1) }),
        var p when p.EndsWith("/resultats", StringComparison.Ordinal) => Json(new[] { Ligne }),
        _ => new HttpResponseMessage(HttpStatusCode.NoContent),
    };

    private IRenderedComponent<Vues> Rendre()
    {
        var cut = Render<Vues>();
        cut.WaitForElement("#vu-requete");
        return cut;
    }

    [Fact]
    public void Liste_les_vues_les_miennes_modifiables_les_partagees_en_lecture_seule()
    {
        Preparer();

        var cut = Rendre();

        cut.FindAll("section")[2].QuerySelectorAll("tbody tr").Should().HaveCount(2);
        cut.Find("button[aria-label='Modifier la vue Mes critiques']").Should().NotBeNull();
        cut.Find("button[aria-label='Supprimer la vue Mes critiques']").Should().NotBeNull();
        cut.Find("button[aria-label='Appliquer la vue Retards équipe']").Should().NotBeNull();
        cut.FindAll("button[aria-label$='Retards équipe']").Select(b => b.GetAttribute("aria-label")).Should().Equal("Appliquer la vue Retards équipe");
        cut.Markup.Should().Contain("Partagée par Chef Service").And.Contain("Direction un");
    }

    [Fact]
    public void Requete_invalide_affiche_message_et_position_lies_au_champ()
    {
        Preparer((r, _) => r.RequestUri!.AbsolutePath == "/api/vues/analyse"
            ? Json(new AnalyseRequeteDto(false, "Champ inconnu « couleur »", 22)) : Reponse(r));
        var cut = Rendre();
        cut.Find("#vu-requete").Input("statut = EN_COURS ET couleur = 1");

        cut.Find("button.toolbar-btn.primary").Click();

        cut.WaitForAssertion(() =>
        {
            cut.Find("#vu-requete-erreur").TextContent.Should().Be("Champ inconnu « couleur » (position 22)");
            var champ = cut.Find("#vu-requete");
            champ.GetAttribute("aria-invalid").Should().Be("true");
            champ.GetAttribute("aria-describedby").Should().Be("vu-requete-aide vu-requete-erreur");
        });
        _requetes.Should().NotContain(q => q.Url == "/api/vues/executer", "une requête invalide n'est jamais exécutée");
    }

    [Fact]
    public void Requete_valide_execute_et_affiche_les_resultats_avec_lien()
    {
        Preparer();
        var cut = Rendre();
        cut.Find("#vu-requete").Input("priorite >= HAUTE");

        cut.Find("button.toolbar-btn.primary").Click();

        cut.WaitForAssertion(() =>
        {
            cut.Find("a[href$='/planification']").TextContent.Should().Be("GP-T1");
            cut.Markup.Should().Contain("Corriger la saisie").And.Contain("Haute").And.Contain("1 résultat(s).");
        });
        _requetes.Where(q => q.Url is "/api/vues/analyse" or "/api/vues/executer").Select(q => q.Url).Should().Equal("/api/vues/analyse", "/api/vues/executer");
        _requetes.Single(q => q.Url == "/api/vues/executer").Corps.Should().Contain("priorite").And.Contain("HAUTE");
    }

    [Fact]
    public void Requete_vide_est_refusee_sans_appel_serveur()
    {
        Preparer();
        var cut = Rendre();

        cut.Find("button.toolbar-btn.primary").Click();

        cut.Find("#vu-requete-erreur").TextContent.Should().Contain("La requête est vide");
        _requetes.Should().NotContain(q => q.Url.StartsWith("/api/vues/a", StringComparison.Ordinal) || q.Url == "/api/vues/executer");
    }

    [Fact]
    public void Enregistrer_sans_nom_signale_l_erreur_sur_le_champ_et_avec_un_nom_cree_la_vue()
    {
        Preparer();
        var cut = Rendre();
        cut.Find("#vu-requete").Input("priorite = HAUTE");

        cut.FindAll("button").Single(b => b.TextContent.Contains("Enregistrer la vue", StringComparison.Ordinal)).Click();
        cut.Find("#vu-nom").GetAttribute("aria-describedby").Should().Be("vu-nom-erreur");
        cut.Find("#vu-nom-erreur").Should().NotBeNull();
        _requetes.Should().NotContain(q => q.Methode == HttpMethod.Post && q.Url == "/api/vues");

        cut.Find("#vu-nom").Input("Mes hautes");
        cut.Find("#vu-partage").Change(Entite.ToString());
        cut.FindAll("button").Single(b => b.TextContent.Contains("Enregistrer la vue", StringComparison.Ordinal)).Click();

        cut.WaitForAssertion(() =>
        {
            var post = _requetes.Should().ContainSingle(q => q.Methode == HttpMethod.Post && q.Url == "/api/vues").Subject;
            post.Corps.Should().Contain("Mes hautes").And.Contain("priorite = HAUTE").And.Contain(Entite.ToString());
        });
    }

    [Fact]
    public void Appliquer_une_vue_charge_sa_requete_et_ses_resultats_du_lecteur()
    {
        Preparer();
        var cut = Rendre();

        cut.Find("button[aria-label='Appliquer la vue Retards équipe']").Click();

        cut.WaitForAssertion(() =>
        {
            cut.Find("#vu-requete").GetAttribute("value").Should().Be("date_echeance < AUJOURDHUI");
            _requetes.Should().Contain(q => q.Methode == HttpMethod.Get && q.Url == $"/api/vues/{Partagee.Id}/resultats");
            cut.Markup.Should().Contain("GP-T1");
        });
    }

    [Fact]
    public void Modifier_envoie_un_PUT_et_supprimer_demande_confirmation()
    {
        Preparer();
        var cut = Rendre();

        cut.Find("button[aria-label='Modifier la vue Mes critiques']").Click();
        cut.Find("#vu-requete").Input("priorite = CRITIQUE");
        cut.FindAll("button").Single(b => b.TextContent.Contains("Mettre à jour la vue", StringComparison.Ordinal)).Click();
        cut.WaitForAssertion(() => _requetes.Should().ContainSingle(q => q.Methode == HttpMethod.Put && q.Url == $"/api/vues/{Mienne.Id}").Which.Corps.Should().Contain("priorite = CRITIQUE"));

        cut.Find("button[aria-label='Supprimer la vue Mes critiques']").Click();
        _requetes.Should().NotContain(q => q.Methode == HttpMethod.Delete);
        cut.Find("[role=dialog] .toolbar-btn.primary").Click();
        cut.WaitForAssertion(() => _requetes.Should().Contain(q => q.Methode == HttpMethod.Delete && q.Url == $"/api/vues/{Mienne.Id}"));
    }

    [Fact]
    public void Etat_erreur_avec_reessayer_quand_le_chargement_echoue()
    {
        Preparer((_, _) => new HttpResponseMessage(HttpStatusCode.InternalServerError));

        var cut = Render<Vues>();

        cut.WaitForAssertion(() => cut.Find("[role=alert] button").TextContent.Should().Be("Réessayer"));
    }
}
