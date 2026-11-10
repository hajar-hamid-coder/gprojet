using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Bunit;
using FluentAssertions;
using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Contracts.Exigences;
using Gprojet.Backend.Contracts.Projets;
using Gprojet.Front.Api;
using Gprojet.Front.Pages.Exigences;
using Gprojet.Front.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Gprojet.Front.Tests;

/// <summary>Pages exigences, fiche (versions, user stories, critères), demandes de changement, règles de gestion et glossaire (P14-T04) : états, badges libellé + icône, droits, texte brut, formulaires et appels d'API.</summary>
[Trait("Category", "Exigences")]
public sealed class ExigencesTests : BunitContext
{
    private sealed class Simule(Func<HttpRequestMessage, HttpResponseMessage> f) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct) => Task.FromResult(f(r));
    }

    private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);
    private static readonly Guid ProjetId = Guid.NewGuid();
    private static readonly Guid Exg1 = Guid.NewGuid();
    private static readonly Guid Exg2 = Guid.NewGuid();
    private static readonly Guid Story1 = Guid.NewGuid();
    private static readonly Guid Critere1 = Guid.NewGuid();

    private readonly List<(HttpMethod Methode, string Url, string? Corps)> _requetes = [];
    private bool _peutEcrire = true;
    private bool _exigencesEnErreur;
    private HttpStatusCode? _refusDecision;
    private HttpStatusCode? _refusTerme;
    private int _total;
    private List<ExigenceDto> _exigences = [];
    private List<ExigenceDto> _versions = [];
    private ExigenceDto _fiche = Exg(Exg1, 1, StatutDeExigence.Brouillon);
    private List<UserStoryDto> _stories = [];
    private List<DemandeChangementDto> _demandes = [];
    private List<RegleGestionDto> _regles = [];
    private List<TermeGlossaireDto> _termes = [];

    public ExigencesTests()
    {
        CultureInfo.CurrentUICulture = CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-MA");
        Services.AddLocalization();
        Services.AddLogging();
        JSInterop.Mode = JSRuntimeMode.Strict;
        JSInterop.SetupVoid("gpDialogue.ouvrir", _ => true).SetVoidResult();
        JSInterop.SetupVoid("gpDialogue.fermer", _ => true).SetVoidResult();
        Services.AddSingleton<ChargementService>();
        Services.AddSingleton<NotificationUiService>();
        Services.AddSingleton<GestionnaireErreursUi>();
        Services.AddSingleton(new ProjetsApiClient(Client()));
        Services.AddSingleton(new ExigencesApiClient(Client()));
        Services.AddSingleton<ProjetsService>();
        Services.AddSingleton<ExigencesService>();
    }

    private HttpClient Client() => new(new Simule(Repondre)) { BaseAddress = new Uri("http://localhost/") };

    private static HttpResponseMessage Json<T>(T v, HttpStatusCode s = HttpStatusCode.OK) => new(s) { Content = JsonContent.Create(v, options: Web) };

    private static HttpResponseMessage Probleme(HttpStatusCode s, string detail) => Json(new { title = "Refus", detail }, s);

    private static ExigenceDto Exg(Guid id, int numero, StatutDeExigence statut, string titre = "Exporter les données", int version = 1, bool courante = true, string? description = null) =>
        new(id, ProjetId, numero, TypeDeExigence.Fonctionnelle, titre, description, PrioriteDeExigence.Must, "Atelier", statut, null, null, version, courante);

    private static DemandeChangementDto Dc(int numero, StatutDeDemandeChangement statut, decimal? jh = null, string? motif = null) =>
        new(Guid.NewGuid(), ProjetId, numero, $"Changer {numero}", "Pourquoi", Exg1, Guid.NewGuid(), null, null, jh is null ? null : "Impact", jh, statut,
            statut is StatutDeDemandeChangement.Acceptee or StatutDeDemandeChangement.Rejetee ? Guid.NewGuid() : null,
            statut is StatutDeDemandeChangement.Acceptee or StatutDeDemandeChangement.Rejetee ? new DateTimeOffset(2026, 3, 2, 10, 0, 0, TimeSpan.Zero) : null, motif);

    private HttpResponseMessage Repondre(HttpRequestMessage r)
    {
        _requetes.Add((r.Method, r.RequestUri!.PathAndQuery, r.Content?.ReadAsStringAsync().Result));
        var chemin = r.RequestUri.AbsolutePath;
        var racine = $"/api/projets/{ProjetId}";
        var ecriture = r.Method != HttpMethod.Get;
        if (chemin == racine)
        {
            return Json(new ProjetDto(ProjetId, "PRJ", "Portail", null, null, null, Guid.NewGuid(), PrioriteProjet.Normale, StatutDeProjet.EnCours,
                ClassificationProjet.Interne, Guid.NewGuid(), Guid.NewGuid(), null, null, null, null, [], 1, PeutEcrireSuivi: _peutEcrire));
        }

        if (chemin == $"{racine}/exigences")
        {
            return ecriture ? Json(Exg(Guid.NewGuid(), 9, StatutDeExigence.Brouillon), HttpStatusCode.Created)
                : _exigencesEnErreur ? new HttpResponseMessage(HttpStatusCode.InternalServerError) : Json(new PageDto<ExigenceDto>(_exigences, _total == 0 ? _exigences.Count : _total, 1, 10));
        }

        if (chemin == $"{racine}/exigences/{Exg1}/versions")
        {
            return Json(_versions);
        }

        if (chemin.StartsWith($"{racine}/exigences/", StringComparison.Ordinal))
        {
            return ecriture && chemin.EndsWith("/statut", StringComparison.Ordinal) ? Json(Exg(Exg1, 1, StatutDeExigence.AValider)) : r.Method == HttpMethod.Delete ? new HttpResponseMessage(HttpStatusCode.NoContent) : Json(_fiche);
        }

        if (chemin == $"{racine}/user-stories")
        {
            return Json(_stories);
        }

        if (chemin.StartsWith($"{racine}/user-stories/", StringComparison.Ordinal))
        {
            return r.Method == HttpMethod.Delete ? new HttpResponseMessage(HttpStatusCode.NoContent) : Json(_stories.FirstOrDefault());
        }

        if (chemin == $"{racine}/regles-gestion")
        {
            return ecriture ? Json(new RegleGestionDto(Guid.NewGuid(), ProjetId, 1, "t", "d"), HttpStatusCode.Created) : Json(_regles);
        }

        if (chemin == $"{racine}/glossaire")
        {
            return ecriture ? (_refusTerme is { } s ? Probleme(s, "Le terme « Matricule » existe déjà dans le glossaire du projet.") : Json(new TermeGlossaireDto(Guid.NewGuid(), ProjetId, "t", "d", null), HttpStatusCode.Created))
                : Json(_termes);
        }

        if (chemin == $"{racine}/demandes-changement")
        {
            return ecriture ? Json(Dc(9, StatutDeDemandeChangement.Soumise), HttpStatusCode.Created) : Json(new PageDto<DemandeChangementDto>(_demandes, _demandes.Count, 1, 10));
        }

        if (chemin.StartsWith($"{racine}/demandes-changement/", StringComparison.Ordinal))
        {
            return _refusDecision is { } refus ? Probleme(refus, "Vous ne pouvez pas décider de votre propre demande de changement.") : Json(Dc(1, StatutDeDemandeChangement.Acceptee));
        }

        return new HttpResponseMessage(HttpStatusCode.NotFound);
    }

    private IRenderedComponent<ExigencesProjet> RendreListe() => Render<ExigencesProjet>(p => p.Add(c => c.ProjetId, ProjetId));

    private IRenderedComponent<FicheExigence> RendreFiche() => Render<FicheExigence>(p => p.Add(c => c.ProjetId, ProjetId).Add(c => c.ExigenceId, Exg1));

    private IRenderedComponent<DemandesChangementProjet> RendreDemandes() => Render<DemandesChangementProjet>(p => p.Add(c => c.ProjetId, ProjetId));

    private IRenderedComponent<ReferentielProjet> RendreReferentiel() => Render<ReferentielProjet>(p => p.Add(c => c.ProjetId, ProjetId));

    private bool Appele(HttpMethod m, string fin) => _requetes.Any(r => r.Methode == m && r.Url.Contains(fin, StringComparison.Ordinal));

    // ---- Liste des exigences ----

    [Fact]
    public void Liste_vide_et_erreur()
    {
        var cut = RendreListe();
        cut.WaitForAssertion(() => cut.Find(".empty-state[role=status] .title").TextContent.Should().Be("Aucune exigence"));

        _exigencesEnErreur = true;
        var erreur = RendreListe();
        erreur.WaitForAssertion(() => erreur.Find("[role=alert] .title").TextContent.Should().Contain("Impossible de charger les exigences"));
        erreur.Find("[role=alert] button.primary").TextContent.Should().Contain("Réessayer");
    }

    [Fact]
    public void Liste_affiche_statuts_avec_icone_et_libelle_et_lien_vers_la_fiche()
    {
        _exigences = [Exg(Exg1, 1, StatutDeExigence.Validee, version: 2), Exg(Exg2, 2, StatutDeExigence.Brouillon, "Importer")];
        var cut = RendreListe();
        cut.WaitForAssertion(() => cut.FindAll("tbody tr").Count.Should().Be(2));

        var l = cut.FindAll("tbody tr");
        l[0].QuerySelector(".exg-statut")!.TextContent.Should().Contain("Validée");
        l[0].QuerySelector(".exg-statut i")!.ClassList.Should().Contain("fa-circle-check");
        l[0].QuerySelector(".exg-statut i")!.GetAttribute("aria-hidden").Should().Be("true");
        l[0].QuerySelector("th a")!.TextContent.Should().Be("EXG-001");
        l[0].QuerySelector("th a")!.GetAttribute("href").Should().Be($"projets/{ProjetId}/exigences/{Exg1}");
        l[0].Children[5].TextContent.Should().Be("2");
        l[0].QuerySelector(".exg-modifier").Should().BeNull("une exigence validée ne se modifie que par une demande de changement");
        l[1].QuerySelector(".exg-statut i")!.ClassList.Should().Contain("fa-pen");
        l[1].QuerySelector(".exg-modifier").Should().NotBeNull();
    }

    [Fact]
    public void Filtres_et_pagination_transmettent_leurs_parametres()
    {
        _exigences = [Exg(Exg1, 1, StatutDeExigence.Brouillon)];
        _total = 25;
        var cut = RendreListe();
        cut.WaitForAssertion(() => cut.Find("#exg-suivant"));

        cut.Find("#exg-suivant").Click();
        cut.WaitForAssertion(() => _requetes.Should().Contain(r => r.Url.Contains("/exigences?page=2&taille=10", StringComparison.Ordinal)));
        cut.Find("#exg-filtre-statut").Change("Validee");
        cut.WaitForAssertion(() => _requetes.Should().Contain(r => r.Url.Contains("page=1&taille=10&statut=Validee", StringComparison.Ordinal)));
        cut.Find("#exg-filtre-type").Change("NonFonctionnelle");
        cut.WaitForAssertion(() => _requetes.Should().Contain(r => r.Url.Contains("type=NonFonctionnelle", StringComparison.Ordinal)));
        cut.Find("#exg-recherche").Change("export & co");
        cut.Find("form[role=search]").Submit();
        cut.WaitForAssertion(() => _requetes.Should().Contain(r => r.Url.Contains("q=export%20%26%20co", StringComparison.Ordinal)));
    }

    [Fact]
    public void Creation_valide_le_titre_puis_envoie_l_exigence()
    {
        var cut = RendreListe();
        cut.WaitForAssertion(() => cut.Find("#exg-ajouter"));
        cut.Find("#exg-ajouter").Click();

        cut.Find("[role=dialog] form").Submit();
        cut.WaitForAssertion(() => cut.FindAll(".validation-message").Should().NotBeEmpty());
        _requetes.Should().NotContain(r => r.Methode == HttpMethod.Post);

        cut.Find("#exg-titre").Change("Exporter en PDF");
        cut.Find("[role=dialog] form").Submit();
        cut.WaitForAssertion(() => _requetes.Should().Contain(r => r.Methode == HttpMethod.Post));
        _requetes.Last(r => r.Methode == HttpMethod.Post).Corps.Should().Contain("Exporter en PDF").And.Contain("Fonctionnelle");
        cut.WaitForAssertion(() => cut.FindAll("[role=dialog]").Should().BeEmpty());
    }

    [Fact]
    public void Observateur_ne_voit_aucun_bouton_d_ecriture()
    {
        _peutEcrire = false;
        _exigences = [Exg(Exg1, 1, StatutDeExigence.Brouillon)];
        var cut = RendreListe();
        cut.WaitForAssertion(() => cut.FindAll("tbody tr").Count.Should().Be(1));

        cut.FindAll("#exg-ajouter, .exg-modifier").Should().BeEmpty();
    }

    // ---- Fiche ----

    [Fact]
    public void Fiche_affiche_versions_stories_et_criteres_en_texte_brut()
    {
        _fiche = Exg(Exg1, 1, StatutDeExigence.Validee, "Titre v2", version: 2, description: "<script>alert(1)</script>");
        _versions = [_fiche, Exg(Exg2, 1, StatutDeExigence.Obsolete, "Titre v1", courante: false)];
        _stories =
        [
            new UserStoryDto(Story1, ProjetId, 1, Exg1, "agent <b>RH</b>", "exporter", "gagner du temps", PrioriteDeExigence.Should, StatutDeUserStory.Prete,
                [new CritereAcceptationDto(Critere1, Story1, 1, "un agent connecté", "il clique", "un fichier est téléchargé")]),
        ];
        var cut = RendreFiche();
        cut.WaitForAssertion(() => cut.FindAll("#exg-versions-titre").Count.Should().Be(1));

        cut.FindAll("script").Should().BeEmpty("le contenu est du texte, jamais du HTML");
        cut.Find(".exg-detail").TextContent.Should().Contain("<script>alert(1)</script>");
        cut.Find("#exg-version-2").TextContent.Should().Contain("Version courante");
        cut.Find("#exg-version-1 a").GetAttribute("href").Should().Be($"projets/{ProjetId}/exigences/{Exg2}");
        cut.Find("#exg-version-1 .status-badge i").ClassList.Should().Contain("fa-box-archive");
        var story = cut.Find($"#exg-us-{Story1}");
        story.TextContent.Should().Contain("US-001").And.Contain("agent <b>RH</b>").And.Contain("Étant donné").And.Contain("un fichier est téléchargé");
        story.QuerySelector(".status-badge i")!.ClassList.Should().Contain("fa-thumbs-up");
    }

    [Fact]
    public void Ancienne_version_est_en_lecture_seule()
    {
        _fiche = Exg(Exg1, 1, StatutDeExigence.Obsolete, "Titre v1", courante: false);
        _versions = [Exg(Exg2, 1, StatutDeExigence.Validee, "Titre v2", version: 2), _fiche];
        var cut = RendreFiche();
        cut.WaitForAssertion(() => cut.Find(".exg-ancienne"));

        cut.Find(".exg-ancienne").TextContent.Should().Contain("lecture seule");
        cut.Find(".exg-ancienne a").GetAttribute("href").Should().Be($"projets/{ProjetId}/exigences/{Exg2}");
        cut.FindAll(".exg-modifier, .exg-statut-btn, #exg-us-ajouter, .exg-supprimer").Should().BeEmpty();
    }

    [Fact]
    public void Changer_le_statut_appelle_l_api()
    {
        _fiche = Exg(Exg1, 1, StatutDeExigence.Brouillon);
        _versions = [_fiche];
        var cut = RendreFiche();
        cut.WaitForAssertion(() => cut.FindAll(".exg-statut-btn").Count.Should().Be(2));

        cut.FindAll(".exg-statut-btn")[0].TextContent.Should().Contain("À valider");
        cut.FindAll(".exg-statut-btn")[0].Click();

        cut.WaitForAssertion(() => _requetes.Should().Contain(r => r.Methode == HttpMethod.Put && r.Url.EndsWith("/statut", StringComparison.Ordinal)));
        _requetes.Last(r => r.Url.EndsWith("/statut", StringComparison.Ordinal)).Corps.Should().Contain("AValider");
    }

    [Fact]
    public void Supprimer_un_critere_demande_confirmation()
    {
        _fiche = Exg(Exg1, 1, StatutDeExigence.Brouillon);
        _versions = [_fiche];
        _stories = [new UserStoryDto(Story1, ProjetId, 1, Exg1, "agent", "exporter", null, PrioriteDeExigence.Should, StatutDeUserStory.Brouillon,
            [new CritereAcceptationDto(Critere1, Story1, 1, "a", "b", "c")])];
        var cut = RendreFiche();
        cut.WaitForAssertion(() => cut.Find(".exg-crit-supprimer"));
        cut.Find(".exg-crit-supprimer").Click();

        _requetes.Should().NotContain(r => r.Methode == HttpMethod.Delete, "confirmation d'abord");
        cut.Find("[role=dialog] button.primary").Click();
        cut.WaitForAssertion(() => _requetes.Should().Contain(r => r.Methode == HttpMethod.Delete && r.Url.EndsWith($"/criteres/{Critere1}", StringComparison.Ordinal)));
    }

    [Fact]
    public void Critere_gherkin_invalide_est_refuse_sans_appel_serveur()
    {
        _fiche = Exg(Exg1, 1, StatutDeExigence.Brouillon);
        _versions = [_fiche];
        _stories = [new UserStoryDto(Story1, ProjetId, 1, Exg1, "agent", "exporter", null, PrioriteDeExigence.Should, StatutDeUserStory.Brouillon, [])];
        var cut = RendreFiche();
        cut.WaitForAssertion(() => cut.Find(".exg-crit-ajouter"));
        cut.Find(".exg-crit-ajouter").Click();

        cut.Find("#crit-donne").Change("un agent");
        cut.Find("[role=dialog] form").Submit();

        cut.WaitForAssertion(() => cut.FindAll(".validation-message").Should().NotBeEmpty());
        _requetes.Should().NotContain(r => r.Methode == HttpMethod.Post);
        cut.Find("#crit-quand").Change("il clique");
        cut.Find("#crit-alors").Change("ça marche");
        cut.Find("[role=dialog] form").Submit();
        cut.WaitForAssertion(() => _requetes.Should().Contain(r => r.Methode == HttpMethod.Post && r.Url.EndsWith("/criteres", StringComparison.Ordinal)));
    }

    // ---- Demandes de changement ----

    [Fact]
    public void Demandes_affichent_statuts_et_actions_selon_l_etat_et_les_droits()
    {
        _demandes = [Dc(1, StatutDeDemandeChangement.Soumise), Dc(2, StatutDeDemandeChangement.EnAnalyse, 3.5m), Dc(3, StatutDeDemandeChangement.Rejetee, motif: "Hors périmètre"), Dc(4, StatutDeDemandeChangement.Acceptee, 2m)];
        var cut = RendreDemandes();
        cut.WaitForAssertion(() => cut.FindAll("tbody tr").Count.Should().Be(4));

        var l = cut.FindAll("tbody tr");
        l[0].QuerySelector(".dc-statut")!.TextContent.Should().Contain("Soumise");
        l[0].QuerySelector(".dc-accepter").Should().BeNull("pas d'acceptation avant l'analyse d'impact");
        l[0].QuerySelector(".dc-analyser").Should().NotBeNull();
        l[1].QuerySelector(".dc-statut")!.TextContent.Should().Contain("Analysée");
        l[1].QuerySelector(".dc-statut i")!.ClassList.Should().Contain("fa-magnifying-glass");
        l[1].TextContent.Should().Contain("3,5 j-h");
        l[1].QuerySelector(".dc-accepter").Should().NotBeNull();
        l[2].QuerySelector(".dc-statut")!.TextContent.Should().Contain("Rejetée");
        l[2].TextContent.Should().Contain("Hors périmètre");
        l[2].QuerySelectorAll("button").Should().BeEmpty();
        l[3].QuerySelector(".dc-statut")!.TextContent.Should().Contain("Validée");
        l[3].QuerySelector(".dc-statut i")!.ClassList.Should().Contain("fa-circle-check");
        l[3].QuerySelectorAll("button").Should().BeEmpty();
    }

    [Fact]
    public void Demandes_sans_droit_d_ecriture_n_ont_aucune_action()
    {
        _peutEcrire = false;
        _demandes = [Dc(1, StatutDeDemandeChangement.EnAnalyse, 3m)];
        var cut = RendreDemandes();
        cut.WaitForAssertion(() => cut.FindAll("tbody tr").Count.Should().Be(1));

        cut.FindAll("button, #dc-ajouter").Should().BeEmpty();
    }

    [Fact]
    public void Rejet_exige_un_motif_puis_appelle_l_api()
    {
        _demandes = [Dc(1, StatutDeDemandeChangement.EnAnalyse, 3m)];
        var cut = RendreDemandes();
        cut.WaitForAssertion(() => cut.Find(".dc-rejeter"));
        cut.Find(".dc-rejeter").Click();

        cut.Find("[role=dialog] form").Submit();
        cut.Find("[role=alert]").TextContent.Should().Contain("obligatoire");
        _requetes.Should().NotContain(r => r.Url.EndsWith("/rejet", StringComparison.Ordinal));
        cut.Find("#dc-motif").Change("Hors périmètre");
        cut.Find("[role=dialog] form").Submit();
        cut.WaitForAssertion(() => _requetes.Should().Contain(r => r.Methode == HttpMethod.Post && r.Url.EndsWith("/rejet", StringComparison.Ordinal)));
        _requetes.Last(r => r.Url.EndsWith("/rejet", StringComparison.Ordinal)).Corps.Should().Contain("\"motif\":").And.Contain("Hors p");
    }

    [Fact]
    public void Acceptation_demande_confirmation_et_un_refus_du_serveur_est_affiche()
    {
        _demandes = [Dc(1, StatutDeDemandeChangement.EnAnalyse, 3m)];
        _refusDecision = HttpStatusCode.Forbidden;
        var cut = RendreDemandes();
        cut.WaitForAssertion(() => cut.Find(".dc-accepter"));
        cut.Find(".dc-accepter").Click();

        _requetes.Should().NotContain(r => r.Url.EndsWith("/acceptation", StringComparison.Ordinal), "confirmation d'abord");
        cut.Find("[role=dialog]").TextContent.Should().Contain("nouvelle version");
        cut.Find("[role=dialog] button.primary").Click();

        cut.WaitForAssertion(() => cut.Find("[role=dialog] .message-erreur").TextContent.Should().Contain("propre demande"));
        _requetes.Should().Contain(r => r.Methode == HttpMethod.Post && r.Url.EndsWith("/acceptation", StringComparison.Ordinal));
    }

    [Fact]
    public void Creation_et_analyse_envoient_leurs_donnees()
    {
        _demandes = [Dc(1, StatutDeDemandeChangement.Soumise)];
        _exigences = [Exg(Exg1, 1, StatutDeExigence.Validee)];
        var cut = RendreDemandes();
        cut.WaitForAssertion(() => cut.Find("#dc-ajouter"));
        cut.Find("#dc-ajouter").Click();

        cut.Find("[role=dialog] form").Submit();
        cut.WaitForAssertion(() => cut.FindAll(".validation-message").Should().NotBeEmpty());
        cut.Find("#dc-titre").Change("Ajouter un export");
        cut.Find("#dc-description").Change("Demande du métier");
        cut.Find("#dc-exigence").Change(Exg1.ToString());
        cut.Find("[role=dialog] form").Submit();
        cut.WaitForAssertion(() => _requetes.Should().Contain(r => r.Methode == HttpMethod.Post && r.Url.EndsWith("/demandes-changement", StringComparison.Ordinal)));
        _requetes.Last(r => r.Methode == HttpMethod.Post).Corps.Should().Contain("Ajouter un export").And.Contain(Exg1.ToString());

        cut.WaitForAssertion(() => cut.Find(".dc-analyser"));
        cut.Find(".dc-analyser").Click();
        cut.Find("#an-texte").Change("Impact modéré");
        cut.Find("#an-jh").Change("3.5");
        cut.Find("[role=dialog] form").Submit();
        cut.WaitForAssertion(() => _requetes.Should().Contain(r => r.Methode == HttpMethod.Put && r.Url.EndsWith("/analyse", StringComparison.Ordinal)));
        _requetes.Last(r => r.Url.EndsWith("/analyse", StringComparison.Ordinal)).Corps.Should().Contain("\"impactChargeJh\":3.5").And.Contain("Impact mod");
    }

    [Fact]
    public void Demandes_vide_et_filtre_par_statut()
    {
        var cut = RendreDemandes();
        cut.WaitForAssertion(() => cut.Find(".empty-state[role=status] .title").TextContent.Should().Be("Aucune demande de changement"));

        cut.Find("#dc-filtre-statut").Change("EnAnalyse");
        cut.WaitForAssertion(() => _requetes.Should().Contain(r => r.Url.Contains("statut=EnAnalyse", StringComparison.Ordinal)));
    }

    // ---- Règles de gestion et glossaire ----

    [Fact]
    public void Referentiel_vide_et_rempli()
    {
        var cut = RendreReferentiel();
        cut.WaitForAssertion(() => cut.FindAll(".empty-state[role=status] .title").Select(t => t.TextContent).Should().Equal("Aucune règle de gestion", "Glossaire vide"));

        _regles = [new RegleGestionDto(Guid.NewGuid(), ProjetId, 1, "Unicité", "Un matricule est unique.")];
        _termes = [new TermeGlossaireDto(Guid.NewGuid(), ProjetId, "Matricule", "Identifiant d'un agent.", "PPR")];
        var rempli = RendreReferentiel();
        rempli.WaitForAssertion(() => rempli.FindAll("tbody tr").Count.Should().Be(2));

        rempli.Markup.Should().Contain("RG-001").And.Contain("Matricule").And.Contain("PPR");
    }

    [Fact]
    public void Terme_en_doublon_affiche_l_erreur_du_serveur_dans_le_dialogue()
    {
        _refusTerme = HttpStatusCode.Conflict;
        var cut = RendreReferentiel();
        cut.WaitForAssertion(() => cut.Find("#ref-glo-ajouter"));
        cut.Find("#ref-glo-ajouter").Click();

        cut.Find("#glo-terme").Change("Matricule");
        cut.Find("#glo-definition").Change("Identifiant");
        cut.Find("[role=dialog] form").Submit();

        cut.WaitForAssertion(() => cut.Find("[role=dialog] .message-erreur").TextContent.Should().Contain("existe déjà"));
    }

    [Fact]
    public void Referentiel_en_lecture_seule_sans_droit_d_ecriture()
    {
        _peutEcrire = false;
        _regles = [new RegleGestionDto(Guid.NewGuid(), ProjetId, 1, "Unicité", "x")];
        var cut = RendreReferentiel();
        cut.WaitForAssertion(() => cut.FindAll("tbody tr").Count.Should().Be(1));

        cut.FindAll("button").Should().BeEmpty();
    }
}
