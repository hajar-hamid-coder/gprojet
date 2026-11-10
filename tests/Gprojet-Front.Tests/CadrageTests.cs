using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Bunit;
using FluentAssertions;
using Gprojet.Backend.Contracts.Cadrage;
using Gprojet.Backend.Contracts.Exigences;
using Gprojet.Backend.Contracts.Projets;
using Gprojet.Front.Api;
using Gprojet.Front.Models.Cadrage;
using Gprojet.Front.Pages.Cadrage;
using Gprojet.Front.Services;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;

namespace Gprojet.Front.Tests;

/// <summary>Flux temps réel factice : le test pousse lui-même les événements.</summary>
internal sealed class FluxCadrageDeTest : IFluxCadrage
{
    public event Action<EvenementCadrageDto>? Recu;

    public event Action<EtatFlux>? EtatChange;

    public List<(Guid Projet, Guid Session)> Rejoints { get; } = [];

    public Task RejoindreAsync(Guid projetId, Guid sessionId, CancellationToken ct = default)
    {
        Rejoints.Add((projetId, sessionId));
        EtatChange?.Invoke(EtatFlux.Connecte);
        return Task.CompletedTask;
    }

    public Task QuitterAsync(Guid sessionId, CancellationToken ct = default) => Task.CompletedTask;

    public void Pousser(EvenementCadrageDto e) => Recu?.Invoke(e);

    public void Changer(EtatFlux etat) => EtatChange?.Invoke(etat);

    public void Dispose()
    {
    }
}

/// <summary>Brainstorming et tableau blanc (P14-T02) : états, anonymat, temps réel avec annonce aria-live, clavier, droits, minuteur serveur.</summary>
[Trait("Category", "Cadrage")]
public sealed class CadrageTests : BunitContext
{
    private sealed class Simule(Func<HttpRequestMessage, HttpResponseMessage> f) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct) => Task.FromResult(f(r));
    }

    private sealed class TempsDeTest(DateTimeOffset maintenant) : TimeProvider
    {
        public DateTimeOffset Maintenant { get; set; } = maintenant;

        public override DateTimeOffset GetUtcNow() => Maintenant;
    }

    private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);
    private static readonly Guid ProjetId = Guid.NewGuid();
    private static readonly Guid SessionId = Guid.NewGuid();
    private static readonly DateTimeOffset T0 = new(2026, 3, 2, 10, 0, 0, TimeSpan.Zero);

    private readonly List<(HttpMethod Methode, string Url, string? Corps)> _requetes = [];
    private readonly FluxCadrageDeTest _flux = new();
    private readonly TempsDeTest _temps = new(T0);
    private bool _peutEcrireProjet = true;
    private bool _enErreur;
    private SessionAtelierDto _session;
    private List<PostItDto> _postIts = [];
    private List<SessionAtelierDto> _sessions = [];
    private List<IdeeDto> _idees = [];
    private List<ClassementIdeeDto> _classement = [];

    public CadrageTests()
    {
        CultureInfo.CurrentUICulture = CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-MA");
        Services.AddLocalization();
        Services.AddLogging();
        JSInterop.Mode = JSRuntimeMode.Strict;
        JSInterop.SetupVoid("gpDialogue.ouvrir", _ => true);
        JSInterop.SetupVoid("gpDialogue.fermer", _ => true);
        JSInterop.SetupVoid("gpTelecharger", _ => true);
        _session = Session();
        Services.AddSingleton<TimeProvider>(_temps);
        Services.AddSingleton<ChargementService>();
        Services.AddSingleton<NotificationUiService>();
        Services.AddSingleton<GestionnaireErreursUi>();
        Services.AddSingleton(new ProjetsApiClient(Client()));
        Services.AddSingleton(new CadrageApiClient(Client()));
        Services.AddSingleton<IFluxCadrage>(_flux);
        Services.AddSingleton<ProjetsService>();
        Services.AddSingleton<CadrageService>();
    }

    private HttpClient Client() => new(new Simule(Repondre)) { BaseAddress = new Uri("http://localhost/") };

    private static HttpResponseMessage Json<T>(T v, HttpStatusCode s = HttpStatusCode.OK) => new(s) { Content = JsonContent.Create(v, options: Web) };

    private static SessionAtelierDto Session(StatutDeSession statut = StatutDeSession.EnCours, bool anonyme = false, bool ecrire = true, bool animer = true,
        short? duree = null, DateTimeOffset? finMinuteur = null, TypeDAtelier type = TypeDAtelier.Libre) =>
        new(SessionId, ProjetId, "Atelier cadrage", type, statut, Guid.NewGuid(), anonyme, T0, null, duree, finMinuteur, T0, ecrire, animer);

    private static PostItDto PostIt(string libelle, string? groupe = null, decimal y = 10, string? auteur = null, bool mien = false, int votes = 0, bool aVote = false, string? exg = null) =>
        new(Guid.NewGuid(), SessionId, libelle, groupe, 0, y, auteur, mien, votes, aVote, exg);

    private HttpResponseMessage Repondre(HttpRequestMessage r)
    {
        _requetes.Add((r.Method, r.RequestUri!.PathAndQuery, r.Content?.ReadAsStringAsync().Result));
        var chemin = r.RequestUri.AbsolutePath;
        if (_enErreur && chemin.Contains("/cadrage/", StringComparison.Ordinal))
        {
            return new HttpResponseMessage(HttpStatusCode.InternalServerError);
        }

        if (chemin == $"/api/projets/{ProjetId}")
        {
            return Json(new ProjetDto(ProjetId, "PRJ", "Portail", null, null, null, Guid.NewGuid(), PrioriteProjet.Normale, StatutDeProjet.EnCours,
                ClassificationProjet.Interne, Guid.NewGuid(), Guid.NewGuid(), null, null, null, null, [], 1, PeutEcrireSuivi: _peutEcrireProjet));
        }

        if (chemin.EndsWith("/cadrage/sessions", StringComparison.Ordinal) && r.Method == HttpMethod.Get)
        {
            return Json(_sessions);
        }

        if (chemin.EndsWith("/idees/classement", StringComparison.Ordinal))
        {
            return Json(_classement);
        }

        if (chemin.EndsWith("/scoring", StringComparison.Ordinal))
        {
            return Json(new IdeeDto(Guid.NewGuid(), ProjetId, 1, "Portail", null, null, null, null, null, StatutDeIdee.Proposee, null, 4, null, 1000, 2m, 0.8m));
        }

        if (chemin.EndsWith("/cadrage/note", StringComparison.Ordinal))
        {
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent("# Note"u8.ToArray()) };
        }

        if (chemin.EndsWith("/cadrage/idees", StringComparison.Ordinal) && r.Method == HttpMethod.Get)
        {
            return Json(_idees);
        }

        if (chemin.EndsWith("/cadrage/idees", StringComparison.Ordinal))
        {
            return Json(new IdeeDto(Guid.NewGuid(), ProjetId, 1, "Portail", null, null, null, null, null, StatutDeIdee.Proposee, null, null, null), HttpStatusCode.Created);
        }

        if (chemin.EndsWith("/convertir-exigence", StringComparison.Ordinal))
        {
            return Json(new ExigenceDto(Guid.NewGuid(), ProjetId, 1, TypeDeExigence.Fonctionnelle, "x", null, PrioriteDeExigence.Should, null, StatutDeExigence.Brouillon, null, null), HttpStatusCode.Created);
        }

        if (chemin.EndsWith("/cadrage/sessions", StringComparison.Ordinal))
        {
            return Json(_session, HttpStatusCode.Created);
        }

        if (chemin.EndsWith("/post-its", StringComparison.Ordinal) && r.Method == HttpMethod.Get)
        {
            return Json(_postIts);
        }

        if (chemin.EndsWith("/post-its", StringComparison.Ordinal))
        {
            return Json(PostIt("Nouveau", null, 10, null, true), HttpStatusCode.Created);
        }

        if (chemin.EndsWith("/position", StringComparison.Ordinal))
        {
            var cible = _postIts.Find(p => chemin.Contains(p.Id.ToString(), StringComparison.Ordinal))!;
            return Json(cible with { Groupe = "Forces", PositionY = 10 });
        }

        if (chemin.EndsWith("/votes", StringComparison.Ordinal))
        {
            var cible = _postIts.Find(p => chemin.Contains(p.Id.ToString(), StringComparison.Ordinal))!;
            return r.Method == HttpMethod.Post ? Json(cible with { NbVotes = cible.NbVotes + 1, AVote = true }) : new HttpResponseMessage(HttpStatusCode.OK);
        }

        if (chemin.Contains("/cadrage/sessions/", StringComparison.Ordinal))
        {
            return Json(_session);
        }

        return new HttpResponseMessage(HttpStatusCode.NotFound);
    }

    private IRenderedComponent<BrainstormingProjet> RendreBrainstorming() => Render<BrainstormingProjet>(p => p.Add(c => c.ProjetId, ProjetId));

    private IRenderedComponent<TableauBlanc> RendreTableau() =>
        Render<TableauBlanc>(p => p.Add(c => c.ProjetId, ProjetId).Add(c => c.SessionId, SessionId));

    // ---- Page brainstorming ----

    [Fact]
    public void Brainstorming_vide_erreur_et_chargement()
    {
        var cut = RendreBrainstorming();
        cut.WaitForAssertion(() => cut.FindAll(".empty-state[role=status] .title").Select(t => t.TextContent).Should().Equal("Aucune session d'atelier", "Aucune idée pour le moment", "Aucune idée à classer"));

        _enErreur = true;
        var erreur = RendreBrainstorming();
        erreur.WaitForAssertion(() => erreur.Find("[role=alert] .title").TextContent.Should().Contain("Impossible de charger le brainstorming"));
        erreur.Find("button.primary").TextContent.Should().Contain("Réessayer");
    }

    [Fact]
    public void Brainstorming_liste_sessions_et_idees_avec_mode_et_conversion()
    {
        _sessions = [Session(anonyme: true, type: TypeDAtelier.Swot)];
        _idees =
        [
            new IdeeDto(Guid.NewGuid(), ProjetId, 1, "Portail <i>citoyen</i>", null, "Trop de files", null, null, null, StatutDeIdee.Proposee, null, null, "Aya Alami"),
            new IdeeDto(Guid.NewGuid(), ProjetId, 2, "Déjà fait", null, null, null, null, null, StatutDeIdee.Convertie, null, null, null),
        ];
        var cut = RendreBrainstorming();
        cut.WaitForAssertion(() => cut.FindAll("tbody tr").Count.Should().Be(3));

        var session = cut.Find("#cad-session-" + SessionId);
        session.TextContent.Should().Contain("Atelier cadrage").And.Contain("SWOT").And.Contain("En cours").And.Contain("Anonyme");
        session.QuerySelector("a.cad-ouvrir")!.GetAttribute("href").Should().Be($"projets/{ProjetId}/brainstorming/{SessionId}");
        cut.Markup.Should().NotContain("<i>citoyen</i>", "le texte est échappé, jamais interprété comme du HTML");
        cut.FindAll("button.cad-convertir").Should().ContainSingle("une idée déjà convertie n'a plus de bouton");

        cut.Find("button.cad-convertir").Click();
        cut.Find("[role=dialog] button.primary").Click();
        cut.WaitForAssertion(() => _requetes.Should().Contain(r => r.Methode == HttpMethod.Post && r.Url.EndsWith("/convertir-exigence", StringComparison.Ordinal)));
    }

    [Fact]
    public void Brainstorming_observateur_ne_voit_aucun_formulaire_ni_bouton_de_conversion()
    {
        _peutEcrireProjet = false;
        _sessions = [Session()];
        _idees = [new IdeeDto(Guid.NewGuid(), ProjetId, 1, "Idée", null, null, null, null, null, StatutDeIdee.Proposee, null, null, null)];
        var cut = RendreBrainstorming();
        cut.WaitForAssertion(() => cut.FindAll("tbody tr").Count.Should().Be(2));

        cut.FindAll("form").Should().BeEmpty();
        cut.FindAll("button.cad-convertir, button[type=submit]").Should().BeEmpty("seule la lecture (tri, note de cadrage) reste");
    }

    [Fact]
    public void Brainstorming_creer_une_session_appelle_l_api()
    {
        var cut = RendreBrainstorming();
        cut.WaitForAssertion(() => cut.Find("#cad-session-titre-champ"));

        cut.Find("form[aria-label='Nouvelle session'] button[type=submit]").HasAttribute("disabled").Should().BeTrue("titre vide");
        cut.Find("#cad-session-titre-champ").Input("Atelier SWOT");
        cut.Find("#cad-session-anonyme").Change(true);
        cut.Find("form[aria-label='Nouvelle session']").Submit();

        cut.WaitForAssertion(() => _requetes.Should().Contain(r => r.Methode == HttpMethod.Post && r.Url.EndsWith("/cadrage/sessions", StringComparison.Ordinal)));
        _requetes.Last(r => r.Methode == HttpMethod.Post).Corps.Should().Contain("Atelier SWOT").And.Contain("\"estAnonyme\":true");
    }

    private static IdeeDto Idee(int n, string titre, StatutDeIdee statut = StatutDeIdee.Retenue) =>
        new(Guid.NewGuid(), ProjetId, n, titre, null, null, null, null, null, statut, null, null, null);

    [Fact]
    public void Brainstorming_choix_du_modele_affiche_description_et_colonnes_dans_la_langue()
    {
        var cut = RendreBrainstorming();
        cut.WaitForAssertion(() => cut.Find("#cad-modele").TextContent.Should().Contain("Colonnes libres"));

        cut.Find("#cad-session-type").Change(TypeDAtelier.Swot.ToString());
        cut.Find("#cad-modele").TextContent.Should().Contain("Forces, faiblesses, opportunités et menaces").And.Contain("Forces, Faiblesses, Opportunités, Menaces");
        cut.Find("#cad-session-titre-champ").Input("Atelier");
        cut.Find("form[aria-label='Nouvelle session']").Submit();
        cut.WaitForAssertion(() => _requetes.Last(r => r.Methode == HttpMethod.Post).Corps.Should().Contain("\"typeAtelier\":\"Swot\""));

        cut.Find("#cad-session-type").Change(TypeDAtelier.PartiesPrenantes.ToString());
        cut.Find("#cad-modele").TextContent.Should().Contain("Pouvoir fort, intérêt fort : gérer de près");
    }

    [Fact]
    public void Priorisation_classement_avec_valeurs_exactes_libelles_et_tri()
    {
        _classement =
        [
            new ClassementIdeeDto(1, 400m, Idee(1, "Portail")),
            new ClassementIdeeDto(2, 8.33m, Idee(3, "Messagerie")),
            new ClassementIdeeDto(null, null, Idee(2, "Sans note")),
        ];
        var cut = RendreBrainstorming();
        cut.WaitForAssertion(() => cut.Find("#pri-classement"));

        string[] Lignes() => [.. cut.FindAll("#pri-classement tbody tr").Select(tr => tr.TextContent)];
        Lignes().Should().HaveCount(3);
        Lignes()[0].Should().Contain("IDE-001").And.Contain("400,00");
        Lignes()[1].Should().Contain("8,33");
        Lignes()[2].Should().Contain("Non évalué", "le libellé, pas la couleur seule, porte l'information");

        cut.FindAll("button.pri-tri")[2].Click(); // score : premier clic croissant (non évalués toujours en fin)
        cut.Find("th[aria-sort=ascending]").TextContent.Should().Contain("Score");
        cut.FindAll("#pri-classement tbody tr")[0].TextContent.Should().Contain("8,33");
        cut.FindAll("#pri-classement tbody tr")[2].TextContent.Should().Contain("Non évalué");

        cut.Find("#pri-methode").Change(MethodesClassement.ValeurEffort);
        cut.WaitForAssertion(() => _requetes.Should().Contain(r => r.Url.EndsWith("/idees/classement?methode=valeur_effort", StringComparison.Ordinal)));
    }

    [Fact]
    public void Priorisation_vide_et_erreur()
    {
        var vide = RendreBrainstorming();
        vide.WaitForAssertion(() => vide.Find(".empty-state .title:contains('Aucune idée à classer')"));

        _enErreur = true;
        var erreur = RendreBrainstorming();
        erreur.WaitForAssertion(() => erreur.Markup.Should().Contain("Impossible de charger le brainstorming"));
    }

    [Fact]
    public void Priorisation_saisie_des_criteres_appelle_l_api_et_la_note_est_telechargee()
    {
        var idee = Idee(1, "Portail");
        _classement = [new ClassementIdeeDto(null, null, idee)];
        var cut = RendreBrainstorming();
        cut.WaitForAssertion(() => cut.Find("#pri-idee"));

        cut.Find("#pri-enregistrer").HasAttribute("disabled").Should().BeTrue("aucune idée choisie");
        cut.Find("#pri-idee").Change(idee.Id.ToString());
        cut.Find("#pri-reach").Change("1000");
        cut.Find("#pri-impact").Change("2");
        cut.Find("#pri-confiance").Change("0.8");
        cut.Find("#pri-valeur").Change("5");
        cut.Find("#pri-effort").Change("4");
        cut.Find("form[aria-label=\"Critères d'une idée\"]").Submit();
        cut.WaitForAssertion(() => _requetes.Should().Contain(r => r.Methode == HttpMethod.Put && r.Url.EndsWith("/scoring", StringComparison.Ordinal)));
        _requetes.Last(r => r.Methode == HttpMethod.Put).Corps.Should().Contain("\"reach\":1000").And.Contain("\"impact\":2").And.Contain("\"confiance\":0.8").And.Contain("\"effort\":4");

        cut.Find("#pri-note").Click();
        cut.WaitForAssertion(() => JSInterop.Invocations.Should().ContainSingle(i => i.Identifier == "gpTelecharger"));
        JSInterop.Invocations["gpTelecharger"].Single().Arguments[1].Should().Be("text/markdown");
    }

    [Fact]
    public void Tableau_a_modele_affiche_les_colonnes_du_modele_dans_la_langue_sans_ajout_de_colonne_libre()
    {
        _session = Session(type: TypeDAtelier.Swot);
        _postIts = [PostIt("Notre équipe", "FORCES")];
        var cut = RendreTableau();
        cut.WaitForAssertion(() => cut.FindAll(".tb-colonne").Count.Should().Be(5));

        cut.FindAll(".tb-colonne h3").Select(h => h.TextContent).Should().Match(t => t.Any(x => x.Contains("Forces")) && t.Any(x => x.Contains("Menaces")));
        cut.FindAll(".tb-colonne").Select(c => c.GetAttribute("data-colonne")).Should().Equal("", "FORCES", "FAIBLESSES", "OPPORTUNITES", "MENACES");
        cut.FindAll("#tb-ajouter-colonne").Should().BeEmpty("le modèle fixe les colonnes");
        cut.Find("[data-colonne=FORCES]").TextContent.Should().Contain("Notre équipe");
    }

    // ---- Tableau blanc ----

    [Fact]
    public void Tableau_vide_erreur_et_connexion_au_groupe_de_la_session()
    {
        var cut = RendreTableau();
        cut.WaitForAssertion(() => cut.Find(".empty-state[role=status] .title").TextContent.Should().Be("Aucun post-it pour le moment"));
        _flux.Rejoints.Should().ContainSingle().Which.Should().Be((ProjetId, SessionId));
        cut.Find("#tb-temps-reel").TextContent.Should().Contain("connecté");

        _enErreur = true;
        var erreur = RendreTableau();
        erreur.WaitForAssertion(() => erreur.Find("[role=alert] .title").TextContent.Should().Contain("Impossible de charger le tableau blanc"));
    }

    [Fact]
    public void Tableau_affiche_les_post_its_par_colonne_avec_liste_aria_et_texte_echappe()
    {
        _postIts = [PostIt("Forces <b>internes</b>", "Forces", auteur: "Aya Alami"), PostIt("Sans colonne"), PostIt("Menace", "Menaces")];
        var cut = RendreTableau();
        cut.WaitForAssertion(() => cut.FindAll(".tb-postit").Count.Should().Be(3));

        cut.FindAll("section.tb-colonne").Select(c => c.GetAttribute("data-colonne")).Should().Equal("", "Forces", "Menaces");
        cut.Find("ul[aria-label='Post-its de la colonne Forces']").QuerySelectorAll("li").Should().ContainSingle();
        cut.Find("ul[aria-label='Post-its de la colonne Sans groupe']").QuerySelectorAll("li").Should().ContainSingle();
        cut.FindAll(".tb-postit").Should().OnlyContain(li => li.GetAttribute("tabindex") == "0" && li.GetAttribute("draggable") == "true");
        cut.FindAll(".tb-postit b").Should().BeEmpty("le texte est échappé, jamais interprété comme du HTML");
        cut.FindAll(".tb-libelle").Select(e => e.InnerHtml).Should().Contain(h => h.Contains("&lt;b&gt;internes&lt;/b&gt;"));
        cut.Find("#tb-aide").TextContent.Should().Contain("flèches");
    }

    [Fact]
    public void Mode_anonyme_est_indique_et_aucun_auteur_n_est_affiche()
    {
        _session = Session(anonyme: true);
        _postIts = [PostIt("Idée")];
        var cut = RendreTableau();
        cut.WaitForAssertion(() => cut.FindAll(".tb-postit").Count.Should().Be(1));

        cut.Find("#tb-mode").TextContent.Should().Contain("Mode anonyme");
        cut.FindAll(".tb-auteur").Should().BeEmpty();
    }

    [Fact]
    public void Mode_nominatif_affiche_l_auteur()
    {
        _postIts = [PostIt("Idée", auteur: "Aya Alami")];
        var cut = RendreTableau();
        cut.WaitForAssertion(() => cut.Find(".tb-auteur").TextContent.Should().Be("Par Aya Alami"));
        cut.Find("#tb-mode").TextContent.Should().Contain("Mode nominatif");
    }

    [Fact]
    public void Un_post_it_recu_en_temps_reel_apparait_et_est_annonce_par_la_region_aria_live()
    {
        var cut = RendreTableau();
        cut.WaitForAssertion(() => cut.Find(".empty-state"));
        var live = cut.Find("#tb-annonce");
        live.GetAttribute("aria-live").Should().Be("polite");
        live.GetAttribute("role").Should().Be("status");

        var recu = PostIt("Venu d'un collègue <script>", "Forces", auteur: "Karim");
        _flux.Pousser(new EvenementCadrageDto(TypesEvenementCadrage.PostItAjoute, SessionId, PostIt: recu));

        cut.WaitForAssertion(() => cut.Find(".tb-postit .tb-libelle").TextContent.Should().Be("Venu d'un collègue <script>"));
        cut.Find("#tb-annonce").TextContent.Should().Be("Post-it ajouté : Venu d'un collègue <script>");
        cut.FindAll("script").Should().BeEmpty();

        // Événement d'une autre session : ignoré.
        _flux.Pousser(new EvenementCadrageDto(TypesEvenementCadrage.PostItAjoute, Guid.NewGuid(), PostIt: PostIt("Ailleurs")));
        cut.FindAll(".tb-postit").Should().ContainSingle();

        _flux.Pousser(new EvenementCadrageDto(TypesEvenementCadrage.VoteChange, SessionId, PostItId: recu.Id, NbVotes: 3));
        cut.WaitForAssertion(() => cut.Find(".tb-votes").TextContent.Should().Be("3"));
        cut.Find("#tb-annonce").TextContent.Should().Contain("3 votes");

        _flux.Pousser(new EvenementCadrageDto(TypesEvenementCadrage.PostItSupprime, SessionId, PostItId: recu.Id));
        cut.WaitForAssertion(() => cut.FindAll(".tb-postit").Should().BeEmpty());
    }

    [Fact]
    public void Observateur_ne_voit_ni_vote_ni_ajout_ni_modification_ni_conversion()
    {
        _session = Session(ecrire: false, animer: false);
        _postIts = [PostIt("Idée", votes: 2, mien: true)];
        var cut = RendreTableau();
        cut.WaitForAssertion(() => cut.FindAll(".tb-postit").Count.Should().Be(1));

        cut.FindAll("form").Should().BeEmpty();
        cut.FindAll("button").Should().BeEmpty();
        cut.Find(".tb-votes-lecture").TextContent.Should().Contain("2 votes");
        cut.Find(".tb-postit").GetAttribute("draggable").Should().Be("false");
    }

    [Fact]
    public void Session_terminee_est_en_lecture_seule()
    {
        _session = Session(StatutDeSession.Terminee, ecrire: false, animer: false);
        _postIts = [PostIt("Idée")];
        var cut = RendreTableau();
        cut.WaitForAssertion(() => cut.Find("#tb-lecture-seule").TextContent.Should().Contain("lecture seule"));
        cut.FindAll("button").Should().BeEmpty();
    }

    [Fact]
    public void Seul_l_animateur_voit_les_boutons_de_cloture_de_minuteur_et_de_conversion()
    {
        _postIts = [PostIt("Idée", mien: false)];
        _session = Session(animer: false);
        var cut = RendreTableau();
        cut.WaitForAssertion(() => cut.FindAll(".tb-postit").Count.Should().Be(1));
        cut.FindAll("#tb-clore, #tb-minuteur-demarrer, .tb-convertir, .tb-supprimer, .tb-modifier").Should().BeEmpty("participant non animateur, post-it d'autrui");
        cut.FindAll(".tb-voter").Should().ContainSingle("tout participant qui écrit peut voter");

        _session = Session(animer: true);
        var animateur = RendreTableau();
        animateur.WaitForAssertion(() => animateur.Find("#tb-clore"));
        animateur.FindAll(".tb-convertir").Should().ContainSingle();
        animateur.Find(".tb-convertir").Click();
        animateur.Find("[role=dialog] button.primary").Click();
        animateur.WaitForAssertion(() => animateur.Find(".tb-exigence").TextContent.Should().Contain("EXG-001"));
        animateur.FindAll(".tb-convertir").Should().BeEmpty("une seule exigence par post-it");
    }

    [Fact]
    public void Voter_appelle_l_api_et_bascule_aria_pressed()
    {
        _postIts = [PostIt("Idée", votes: 1)];
        var cut = RendreTableau();
        cut.WaitForAssertion(() => cut.Find(".tb-voter"));
        cut.Find(".tb-voter").GetAttribute("aria-pressed").Should().Be("false");

        cut.Find(".tb-voter").Click();
        cut.WaitForAssertion(() => cut.Find(".tb-voter").GetAttribute("aria-pressed").Should().Be("true"));
        cut.Find(".tb-votes").TextContent.Should().Be("2");
        _requetes.Should().Contain(r => r.Methode == HttpMethod.Post && r.Url.EndsWith("/votes", StringComparison.Ordinal));

        cut.Find(".tb-voter").Click();
        cut.WaitForAssertion(() => cut.Find(".tb-voter").GetAttribute("aria-pressed").Should().Be("false"));
        _requetes.Should().Contain(r => r.Methode == HttpMethod.Delete && r.Url.EndsWith("/votes", StringComparison.Ordinal));
    }

    [Fact]
    public void Deplacement_au_clavier_envoie_la_nouvelle_colonne_et_est_annonce()
    {
        _postIts = [PostIt("Idée", null), PostIt("Autre", "Forces")];
        var cut = RendreTableau();
        cut.WaitForAssertion(() => cut.FindAll(".tb-postit").Count.Should().Be(2));

        cut.Find("li[data-postit='" + _postIts[0].Id + "']").KeyDown(new KeyboardEventArgs { Key = "ArrowRight" });

        cut.WaitForAssertion(() => _requetes.Should().Contain(r => r.Methode == HttpMethod.Put && r.Url.EndsWith("/position", StringComparison.Ordinal)));
        _requetes.Last(r => r.Url.EndsWith("/position", StringComparison.Ordinal)).Corps.Should().Contain("\"groupe\":\"Forces\"").And.Contain("\"positionY\":20");
        cut.WaitForAssertion(() => cut.Find("#tb-annonce").TextContent.Should().Contain("Post-it déplacé"));

        // Bord du tableau : aucune requête.
        var avant = _requetes.Count(r => r.Url.EndsWith("/position", StringComparison.Ordinal));
        cut.Find("li[data-postit='" + _postIts[1].Id + "']").KeyDown(new KeyboardEventArgs { Key = "ArrowLeft" });
        cut.WaitForAssertion(() => _requetes.Count(r => r.Url.EndsWith("/position", StringComparison.Ordinal)).Should().Be(avant + 1), TimeSpan.FromSeconds(2));
    }

    [Fact]
    public void Minuteur_se_decompte_sur_l_heure_du_serveur_meme_si_l_horloge_locale_derive()
    {
        // Le serveur dit : maintenant = T0, fin = T0 + 5 min. Le décalage mesuré est appliqué à l'horloge locale.
        _session = Session(duree: 5, finMinuteur: T0.AddMinutes(5)) with { MaintenantServeur = T0.AddHours(3) };
        var cut = RendreTableau();
        cut.WaitForAssertion(() => cut.Find("#tb-minuteur"));
        // Locale = T0, serveur = T0 + 3 h => la fin (T0 + 5 min) est dépassée pour le serveur : 'terminé', et non 5 min d'après l'horloge locale.
        cut.Find("#tb-minuteur").TextContent.Should().Contain("Minuteur terminé");

        _session = Session(duree: 5, finMinuteur: T0.AddMinutes(5));
        var normal = RendreTableau();
        normal.WaitForAssertion(() => normal.Find("#tb-minuteur").TextContent.Should().Be("Temps restant : 05:00"));
        normal.Find("#tb-minuteur").GetAttribute("role").Should().Be("timer");
    }

    [Fact]
    public void Evenement_de_minuteur_et_de_cloture_met_a_jour_la_session_sans_donner_de_droits()
    {
        _session = Session(animer: false);
        _postIts = [PostIt("Idée")];
        var cut = RendreTableau();
        cut.WaitForAssertion(() => cut.FindAll(".tb-postit").Count.Should().Be(1));

        _flux.Pousser(new EvenementCadrageDto(TypesEvenementCadrage.MinuteurDemarre, SessionId, Session: Session(animer: true, duree: 10, finMinuteur: T0.AddMinutes(10)) with { PeutEcrire = false, PeutAnimer = false }));
        cut.WaitForAssertion(() => cut.Find("#tb-minuteur").TextContent.Should().Be("Temps restant : 10:00"));
        cut.FindAll("#tb-clore").Should().BeEmpty("un événement ne confère jamais de droit");
        cut.FindAll(".tb-voter").Should().ContainSingle("les droits de l'appelant sont conservés");

        _flux.Pousser(new EvenementCadrageDto(TypesEvenementCadrage.SessionClose, SessionId, Session: Session(StatutDeSession.Terminee) with { PeutEcrire = false, PeutAnimer = false }));
        cut.WaitForAssertion(() => cut.Find("#tb-lecture-seule"));
        cut.FindAll(".tb-voter").Should().BeEmpty();
        cut.Find("#tb-annonce").TextContent.Should().Contain("Session terminée");
    }

    // ---- Modèle d'état ----

    [Fact]
    public void Etat_fusionne_les_evenements_en_conservant_ce_qui_est_propre_a_l_appelant()
    {
        var etat = new TableauBlancEtat(_temps);
        var mien = PostIt("A", "Forces", mien: true, aVote: true, votes: 1);
        etat.Charger(Session(), [mien]);

        etat.Appliquer(new EvenementCadrageDto(TypesEvenementCadrage.PostItDeplace, SessionId, PostIt: mien with { Groupe = "Menaces", EstMien = false, AVote = false, NbVotes = 1 }));

        etat.PostIts.Should().ContainSingle().Which.Should().Match<PostItDto>(p => p.Groupe == "Menaces" && p.EstMien && p.AVote);
    }

    [Fact]
    public void Cibles_clavier_haut_et_bas_echangent_par_position_intermediaire()
    {
        var a = PostIt("A", null, 10);
        var b = PostIt("B", null, 20);
        var c = PostIt("C", null, 30);
        var etat = new TableauBlancEtat(_temps);
        etat.Charger(Session(), [a, b, c]);
        string[] colonnes = [""];

        etat.CibleClavier(c, SensDeplacement.Haut, colonnes)!.Value.Y.Should().Be(15m);
        etat.CibleClavier(a, SensDeplacement.Bas, colonnes)!.Value.Y.Should().Be(25m);
        etat.CibleClavier(a, SensDeplacement.Haut, colonnes).Should().BeNull();
        etat.CibleClavier(c, SensDeplacement.Bas, colonnes).Should().BeNull();
        etat.CibleClavier(a, SensDeplacement.Gauche, colonnes).Should().BeNull();
    }
}
