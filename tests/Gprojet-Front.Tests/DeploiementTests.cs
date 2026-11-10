using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Bunit;
using FluentAssertions;
using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Contracts.Deploiement;
using Gprojet.Backend.Contracts.Projets;
using Gprojet.Front.Api;
using Gprojet.Front.Components;
using Gprojet.Front.Pages.Deploiement;
using Gprojet.Front.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Gprojet.Front.Tests;

/// <summary>Pages environnements et historique des déploiements, cartes DORA (P13-T05) : états, badges libellé + icône, droits, lien de journaux sûr, valeurs exactes.</summary>
[Trait("Category", "Deploiement")]
public sealed class DeploiementTests : BunitContext
{
    private sealed class Simule(Func<HttpRequestMessage, HttpResponseMessage> f) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct) => Task.FromResult(f(r));
    }

    private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);
    private static readonly Guid ProjetId = Guid.NewGuid();
    private static readonly Guid Prod = Guid.NewGuid();
    private static readonly Guid Recette = Guid.NewGuid();
    private static readonly DateTimeOffset T0 = new(2026, 3, 2, 10, 0, 0, TimeSpan.Zero);

    private readonly List<(HttpMethod Methode, string Url, string? Corps)> _requetes = [];
    private bool _peutEcrire = true;
    private bool _environnementsEnErreur;
    private bool _historiqueEnErreur;
    private List<EnvironnementDto> _environnements = [];
    private List<DeploiementDto> _deploiements = [];
    private IndicateursDoraDto _dora = new(30, 4, 0.93, 1.0, 1.125, 5, 2, 0.4, 2, 1.8333, "Faible", Prod, "Production");

    public DeploiementTests()
    {
        CultureInfo.CurrentUICulture = CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-MA");
        Services.AddLocalization();
        Services.AddLogging();
        JSInterop.Mode = JSRuntimeMode.Strict;
        JSInterop.SetupVoid("gpDialogue.ouvrir", _ => true);
        JSInterop.SetupVoid("gpDialogue.fermer", _ => true);
        Services.AddSingleton<ChargementService>();
        Services.AddSingleton<NotificationUiService>();
        Services.AddSingleton<GestionnaireErreursUi>();
        Services.AddSingleton(new ProjetsApiClient(Client()));
        Services.AddSingleton(new DeploiementsApiClient(Client()));
        Services.AddSingleton<ProjetsService>();
        Services.AddSingleton<DeploiementService>();
    }

    private HttpClient Client() => new(new Simule(Repondre)) { BaseAddress = new Uri("http://localhost/") };

    private static HttpResponseMessage Json<T>(T v, HttpStatusCode s = HttpStatusCode.OK) => new(s) { Content = JsonContent.Create(v, options: Web) };

    private static EnvironnementDto Env(Guid id, TypeDeEnvironnement type, string nom, string? url, EtatEnvironnementDto? etat) =>
        new(id, ProjetId, type, nom, url, null, null, 1, null, etat);

    private static EtatEnvironnementDto Etat(Guid id, EtatDeSante sante, string? version, string? journaux) =>
        new(id, version, T0, journaux, sante, 200, 12, T0, null);

    private static DeploiementDto Dep(string version, StatutDuDeploiement statut, Guid env = default, string[]? tickets = null, bool rollback = false, bool approuve = false, int dureeMin = 5) =>
        new(Guid.NewGuid(), env == default ? Prod : env, env == Recette ? "Recette" : "Production", env == Recette ? TypeDeEnvironnement.Recette : TypeDeEnvironnement.Prod, version, statut,
            T0, statut == StatutDuDeploiement.Planifie ? null : T0.AddMinutes(dureeMin), null, null, null, tickets ?? [], rollback, null, approuve ? T0 : null, "Aya Alami");

    private HttpResponseMessage Repondre(HttpRequestMessage r)
    {
        _requetes.Add((r.Method, r.RequestUri!.PathAndQuery, r.Content?.ReadAsStringAsync().Result));
        var chemin = r.RequestUri.AbsolutePath;
        if (chemin == $"/api/projets/{ProjetId}")
        {
            return Json(new ProjetDto(ProjetId, "PRJ", "Portail", null, null, null, Guid.NewGuid(), PrioriteProjet.Normale, StatutDeProjet.EnCours,
                ClassificationProjet.Interne, Guid.NewGuid(), Guid.NewGuid(), null, null, null, null, [], 1, PeutEcrireSuivi: _peutEcrire));
        }

        if (chemin.EndsWith("/environnements", StringComparison.Ordinal))
        {
            return _environnementsEnErreur ? new HttpResponseMessage(HttpStatusCode.InternalServerError) : Json(_environnements);
        }

        if (chemin.EndsWith("/etat/sonder", StringComparison.Ordinal))
        {
            return Json(Etat(Prod, EtatDeSante.Ok, "v1", null));
        }

        if (chemin.EndsWith("/indicateurs", StringComparison.Ordinal))
        {
            return Json(_dora);
        }

        if (chemin.EndsWith("/rollback", StringComparison.Ordinal) || (r.Method == HttpMethod.Post && chemin.EndsWith("/deploiements", StringComparison.Ordinal)))
        {
            return Json(Dep("v1.0", StatutDuDeploiement.EnCours), HttpStatusCode.Created);
        }

        if (r.Method == HttpMethod.Post && (chemin.EndsWith("/approuver", StringComparison.Ordinal) || chemin.EndsWith("/refuser", StringComparison.Ordinal)))
        {
            return Json(Dep("v2", StatutDuDeploiement.EnCours));
        }

        if (chemin.EndsWith("/deploiements", StringComparison.Ordinal))
        {
            return _historiqueEnErreur ? new HttpResponseMessage(HttpStatusCode.InternalServerError)
                : Json(new PageDto<DeploiementDto>(_deploiements, _deploiements.Count, 1, 10));
        }

        return new HttpResponseMessage(HttpStatusCode.NotFound);
    }

    private IRenderedComponent<EnvironnementsProjet> RendreEnvironnements() => Render<EnvironnementsProjet>(p => p.Add(c => c.ProjetId, ProjetId));

    private IRenderedComponent<HistoriqueDeploiements> RendreHistorique() => Render<HistoriqueDeploiements>(p => p.Add(c => c.ProjetId, ProjetId));

    // ---- Environnements ----

    [Fact]
    public void Environnements_vide_erreur_et_chargement()
    {
        var cut = RendreEnvironnements();
        cut.WaitForAssertion(() => cut.Find(".empty-state[role=status] .title").TextContent.Should().Be("Aucun environnement"));

        _environnementsEnErreur = true;
        var erreur = RendreEnvironnements();
        erreur.WaitForAssertion(() => erreur.Find("[role=alert] .title").TextContent.Should().Contain("Impossible de charger les environnements"));
        erreur.Find("button.primary").TextContent.Should().Contain("Réessayer");
    }

    [Fact]
    public void Environnements_affichent_sante_version_et_lien_de_journaux_sur()
    {
        _environnements =
        [
            Env(Prod, TypeDeEnvironnement.Prod, "Production", "https://prod.etat.ma", Etat(Prod, EtatDeSante.Ok, "v1.2", "https://gitlab.etat.ma/p/-/pipelines/7")),
            Env(Recette, TypeDeEnvironnement.Recette, "Recette", "javascript:alert(1)", Etat(Recette, EtatDeSante.Ko, "v1.3", "javascript:alert(2)")),
            Env(Guid.NewGuid(), TypeDeEnvironnement.Dev, "Dev", null, null),
        ];
        var cut = RendreEnvironnements();
        cut.WaitForAssertion(() => cut.FindAll("tbody tr").Count.Should().Be(3));

        var lignes = cut.FindAll("tbody tr");
        lignes[0].QuerySelector(".dep-sante")!.TextContent.Should().Contain("En service");
        lignes[0].QuerySelector(".dep-sante i")!.ClassList.Should().Contain("fa-heart-pulse");
        lignes[0].QuerySelector(".dep-sante i")!.GetAttribute("aria-hidden").Should().Be("true");
        lignes[0].TextContent.Should().Contain("v1.2").And.Contain("Production");
        var journaux = lignes[0].QuerySelector("a.dep-journaux")!;
        journaux.GetAttribute("href").Should().Be("https://gitlab.etat.ma/p/-/pipelines/7");
        journaux.GetAttribute("rel").Should().Be("noopener noreferrer");

        lignes[1].QuerySelector(".dep-sante")!.TextContent.Should().Contain("Hors service");
        lignes[1].QuerySelector(".dep-sante i")!.ClassList.Should().Contain("fa-heart-crack");
        lignes[1].QuerySelector("a")!.Should().BeNull("aucune adresse javascript: n'est rendue en lien");
        cut.Markup.Should().NotContain("href=\"javascript:");

        lignes[2].QuerySelector(".dep-sante")!.TextContent.Should().Contain("Inconnu");
        lignes[2].QuerySelector(".dep-sante i")!.ClassList.Should().Contain("fa-circle-question");
    }

    [Fact]
    public void Observateur_ne_voit_aucun_bouton_d_action()
    {
        _peutEcrire = false;
        _environnements = [Env(Prod, TypeDeEnvironnement.Prod, "Production", null, null)];
        var cut = RendreEnvironnements();
        cut.WaitForAssertion(() => cut.FindAll("tbody tr").Count.Should().Be(1));

        cut.FindAll("button").Should().BeEmpty();
    }

    [Fact]
    public void Sonder_deployer_et_rollback_appellent_l_api_apres_confirmation()
    {
        _environnements = [Env(Prod, TypeDeEnvironnement.Prod, "Production", null, null)];
        var cut = RendreEnvironnements();
        cut.WaitForAssertion(() => cut.Find(".dep-sonder"));

        cut.Find(".dep-sonder").Click();
        cut.WaitForAssertion(() => _requetes.Should().Contain(r => r.Methode == HttpMethod.Post && r.Url.EndsWith("/etat/sonder", StringComparison.Ordinal)));

        cut.Find(".dep-deployer").Click();
        cut.Find("form").Submit(); // version vide : refus sans appel serveur
        cut.Find("[role=alert]").TextContent.Should().Contain("obligatoire");
        _requetes.Should().NotContain(r => r.Url.EndsWith($"/projets/{ProjetId}/deploiements", StringComparison.Ordinal) && r.Methode == HttpMethod.Post);
        cut.Find("#dep-version").Change("v2.0.1");
        cut.Find("form").Submit();
        cut.WaitForAssertion(() => _requetes.Should().Contain(r => r.Methode == HttpMethod.Post && r.Url.EndsWith("/deploiements", StringComparison.Ordinal)));
        _requetes.Last(r => r.Methode == HttpMethod.Post && r.Url.EndsWith("/deploiements", StringComparison.Ordinal)).Corps.Should().Contain("v2.0.1").And.Contain(Prod.ToString());

        cut.WaitForAssertion(() => cut.FindAll("[role=dialog]").Should().BeEmpty());
        cut.Find(".dep-rollback").Click();
        _requetes.Should().NotContain(r => r.Url.EndsWith("/rollback", StringComparison.Ordinal), "confirmation d'abord");
        cut.Find("[role=dialog] button.primary").Click();
        cut.WaitForAssertion(() => _requetes.Should().Contain(r => r.Methode == HttpMethod.Post && r.Url.EndsWith($"/environnements/{Prod}/rollback", StringComparison.Ordinal)));
    }

    // ---- Historique ----

    [Fact]
    public void Historique_vide_et_erreur()
    {
        var cut = RendreHistorique();
        cut.WaitForAssertion(() => cut.Find(".empty-state[role=status] .title").TextContent.Should().Be("Aucun déploiement"));

        _historiqueEnErreur = true;
        var erreur = RendreHistorique();
        erreur.WaitForAssertion(() => erreur.Find("[role=alert] .title").TextContent.Should().Contain("Impossible de charger les déploiements"));
    }

    [Fact]
    public void Historique_affiche_statuts_avec_icone_et_libelle_et_les_details()
    {
        _deploiements =
        [
            Dep("v2.0", StatutDuDeploiement.Reussi, tickets: ["GP-1", "GP-2"], approuve: true, dureeMin: 12),
            Dep("v1.0", StatutDuDeploiement.Echec, rollback: true),
            Dep("v3.0", StatutDuDeploiement.EnCours),
            Dep("v4.0", StatutDuDeploiement.Annule),
        ];
        var cut = RendreHistorique();
        cut.WaitForAssertion(() => cut.FindAll("tbody tr").Count.Should().Be(4));

        var l = cut.FindAll("tbody tr");
        l[0].QuerySelector(".dep-statut")!.TextContent.Should().Contain("Réussi");
        l[0].QuerySelector(".dep-statut i")!.ClassList.Should().Contain("fa-circle-check");
        l[0].QuerySelector(".dep-tickets")!.TextContent.Should().Be("GP-1, GP-2");
        l[0].TextContent.Should().Contain("12 min").And.Contain("Aya Alami").And.Contain("Approuvé le");
        l[1].QuerySelector(".dep-statut")!.TextContent.Should().Contain("Échec");
        l[1].QuerySelector(".dep-statut i")!.ClassList.Should().Contain("fa-circle-xmark");
        l[1].Children[7].TextContent.Should().Be("Oui");
        l[2].QuerySelector(".dep-statut i")!.ClassList.Should().Contain("fa-spinner");
        l[3].QuerySelector(".dep-statut")!.TextContent.Should().Contain("Annulé");
    }

    [Fact]
    public void Filtre_par_environnement_relit_l_historique_avec_l_identifiant()
    {
        _environnements = [Env(Prod, TypeDeEnvironnement.Prod, "Production", null, null), Env(Recette, TypeDeEnvironnement.Recette, "Recette", null, null)];
        var cut = RendreHistorique();
        cut.WaitForAssertion(() => cut.Find("#dep-filtre-env"));

        cut.Find("#dep-filtre-env").Change(Recette.ToString());

        cut.WaitForAssertion(() => _requetes.Should().Contain(r => r.Url.Contains("/deploiements?page=1&taille=10&environnementId=" + Recette, StringComparison.Ordinal)));
    }

    [Fact]
    public void Approuver_et_refuser_ne_sont_proposes_qu_en_ecriture_sur_un_deploiement_en_attente()
    {
        _deploiements = [Dep("v5.0", StatutDuDeploiement.Planifie)];
        var cut = RendreHistorique();
        cut.WaitForAssertion(() => cut.Find(".dep-attente").TextContent.Should().Contain("En attente d'approbation"));

        cut.Find(".dep-approuver").Click();
        cut.WaitForAssertion(() => _requetes.Should().Contain(r => r.Methode == HttpMethod.Post && r.Url.EndsWith("/approuver", StringComparison.Ordinal)));

        cut.Find(".dep-refuser").Click();
        cut.Find("#dep-motif").Change("Pas de recette");
        cut.Find("form").Submit();
        cut.WaitForAssertion(() => _requetes.Should().Contain(r => r.Url.EndsWith("/refuser", StringComparison.Ordinal)));
        _requetes.Last(r => r.Url.EndsWith("/refuser", StringComparison.Ordinal)).Corps.Should().Contain("Pas de recette");
    }

    [Fact]
    public void Observateur_ne_peut_ni_approuver_ni_refuser()
    {
        _peutEcrire = false;
        _deploiements = [Dep("v5.0", StatutDuDeploiement.Planifie)];
        var cut = RendreHistorique();
        cut.WaitForAssertion(() => cut.Find(".dep-attente"));

        cut.FindAll(".dep-approuver, .dep-refuser").Should().BeEmpty();
    }

    // ---- DORA ----

    [Fact]
    public void Cartes_dora_affichent_les_valeurs_exactes_du_serveur()
    {
        var cut = Render<IndicateursDoraCartes>(p => p.Add(c => c.ProjetId, ProjetId));
        cut.WaitForAssertion(() => cut.Find("#dep-dora-frequence"));

        cut.Find("#dep-dora-frequence .stat-value").TextContent.Should().Be($"{0.93.ToString("0.##", CultureInfo.CurrentCulture)} / semaine");
        cut.Find("#dep-dora-frequence .stat-hint").TextContent.Should().Contain("4 déploiement");
        cut.Find("#dep-dora-delai .stat-value").TextContent.Should().Be($"{1.0.ToString("0.##", CultureInfo.CurrentCulture)} h");
        cut.Find("#dep-dora-delai .stat-hint").TextContent.Should().Contain($"{1.125.ToString("0.##", CultureInfo.CurrentCulture)} h");
        cut.Find("#dep-dora-taux .stat-value").TextContent.Should().Be($"{40.0.ToString("0.#", CultureInfo.CurrentCulture)} %");
        cut.Find("#dep-dora-taux .stat-hint").TextContent.Should().Contain("2 échec(s) sur 5");
        cut.Find("#dep-dora-retablissement .stat-value").TextContent.Should().Be($"{1.8333.ToString("0.##", CultureInfo.CurrentCulture)} h");
        cut.Find("#dep-dora-classement").TextContent.Should().Contain("Faible");
    }

    [Fact]
    public void Cartes_dora_valeurs_non_calculables_vide_et_fenetre()
    {
        _dora = new IndicateursDoraDto(30, 1, 0.23, 0.5, 0.5, 1, 0, 0, 0, null, "Moyen", Prod, "Production");
        var cut = Render<IndicateursDoraCartes>(p => p.Add(c => c.ProjetId, ProjetId));
        cut.WaitForAssertion(() => cut.Find("#dep-dora-retablissement .stat-value").TextContent.Should().Be("Non calculable"));

        cut.Find("#dep-dora-jours").Change("90");
        cut.WaitForAssertion(() => _requetes.Should().Contain(r => r.Url.EndsWith("/indicateurs?jours=90", StringComparison.Ordinal)));

        _dora = new IndicateursDoraDto(30, 0, null, null, null, 0, 0, null, 0, null, null, Prod, "Production");
        var vide = Render<IndicateursDoraCartes>(p => p.Add(c => c.ProjetId, ProjetId));
        vide.WaitForAssertion(() => vide.Find(".empty-state .title").TextContent.Should().Be("Pas encore de données"));
    }

    [Fact]
    public void Cartes_dora_en_erreur_proposent_de_reessayer()
    {
        _dora = null!;
        var cut = Render<IndicateursDoraCartes>(p => p.Add(c => c.ProjetId, ProjetId));
        cut.WaitForAssertion(() => cut.Find("[role=alert] .title").TextContent.Should().Contain("Impossible de charger les indicateurs"));
    }
}
