using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Bunit;
using FluentAssertions;
using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Contracts.Conception;
using Gprojet.Backend.Contracts.Projets;
using Gprojet.Front.Api;
using Gprojet.Front.Models.Conception;
using Gprojet.Front.Pages.Conception;
using Gprojet.Front.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Gprojet.Front.Tests;

/// <summary>Conception des écrans (P14-T05) : inventaire, arbre ARIA, fiche (champs ordonnés, contraintes héritées, réordonnancement clavier et glisser-déposer), droits et états.</summary>
[Trait("Category", "Conception")]
public sealed class ConceptionTests : BunitContext
{
    private sealed class Simule(Func<HttpRequestMessage, HttpResponseMessage> f) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct) => Task.FromResult(f(r));
    }

    private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);
    private static readonly Guid ProjetId = Guid.NewGuid();
    private static readonly Guid Ecran1 = Guid.NewGuid();
    private static readonly Guid Ecran2 = Guid.NewGuid();
    private static readonly Guid Entite1 = Guid.NewGuid();
    private static readonly Guid ChampA = Guid.NewGuid();
    private static readonly Guid ChampB = Guid.NewGuid();
    private static readonly Guid ChampC = Guid.NewGuid();

    private readonly List<(HttpMethod Methode, string Url, string? Corps)> _requetes = [];
    private bool _peutEcrire = true;
    private bool _listeEnErreur;
    private List<EcranDto> _ecrans = [];
    private ArborescenceEcransDto _arborescence = new([]);
    private FicheEcranDto _fiche = Fiche();

    public ConceptionTests()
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
        Services.AddSingleton(new ConceptionApiClient(Client()));
        Services.AddSingleton(new ModelisationApiClient(Client()));
        Services.AddSingleton<ProjetsService>();
        Services.AddSingleton<ConceptionService>();
    }

    private HttpClient Client() => new(new Simule(Repondre)) { BaseAddress = new Uri("http://localhost/") };

    private static HttpResponseMessage Json<T>(T v, HttpStatusCode s = HttpStatusCode.OK) => new(s) { Content = JsonContent.Create(v, options: Web) };

    private static EcranDto Ecran(Guid id, int numero, string nom, string? module = "Dossiers", StatutDeEcran statut = StatutDeEcran.Brouillon, Guid? entite = null) =>
        new(id, ProjetId, numero, nom, module, null, null, TypeDeEcran.Formulaire, statut, entite, 3, 1);

    private static ChampEcranDto Champ(Guid id, int ordre, string nom, bool obligatoire = false, bool herite = false, Guid? attribut = null) =>
        new(id, Ecran1, ordre, "Libellé " + nom, nom, TypeDeChamp.Texte, obligatoire, null, null, attribut,
            new ContraintesChampDto(obligatoire, herite, herite ? 40 : null, false, null, null, null, null, TypeDeChamp.Texte));

    private static FicheEcranDto Fiche(Guid? entite = null) => new(Ecran(Ecran1, 1, "Fiche dossier", entite: entite),
        [Champ(ChampA, 1, "a", obligatoire: true, herite: true, attribut: Guid.NewGuid()), Champ(ChampB, 2, "b"), Champ(ChampC, 3, "c")],
        [new ActionEcranDto(Guid.NewGuid(), Ecran1, 1, "Ouvrir", TypeDeAction.Naviguer, null, null, Ecran2)]);

    private HttpResponseMessage Repondre(HttpRequestMessage r)
    {
        _requetes.Add((r.Method, r.RequestUri!.PathAndQuery, r.Content?.ReadAsStringAsync().Result));
        var chemin = r.RequestUri.AbsolutePath;
        var racine = $"/api/projets/{ProjetId}";
        if (chemin == racine)
        {
            return Json(new ProjetDto(ProjetId, "PRJ", "Portail", null, null, null, Guid.NewGuid(), PrioriteProjet.Normale, StatutDeProjet.EnCours,
                ClassificationProjet.Interne, Guid.NewGuid(), Guid.NewGuid(), null, null, null, null, [], 1, PeutEcrireSuivi: _peutEcrire));
        }

        if (chemin == $"{racine}/conception/ecrans")
        {
            return _listeEnErreur ? new HttpResponseMessage(HttpStatusCode.InternalServerError) : Json(new PageDto<EcranDto>(_ecrans, _ecrans.Count, 1, 10));
        }

        if (chemin == $"{racine}/conception/ecrans/arborescence")
        {
            return Json(_arborescence);
        }

        if (chemin.StartsWith($"{racine}/conception/ecrans/{Ecran1}", StringComparison.Ordinal))
        {
            return r.Method == HttpMethod.Delete ? new HttpResponseMessage(HttpStatusCode.NoContent) : Json(_fiche);
        }

        if (chemin == $"{racine}/modeles")
        {
            return Json(Array.Empty<object>());
        }

        return new HttpResponseMessage(HttpStatusCode.NotFound);
    }

    private IRenderedComponent<EcransProjet> RendreListe() => Render<EcransProjet>(p => p.Add(c => c.ProjetId, ProjetId));

    private IRenderedComponent<FicheEcran> RendreFiche() => Render<FicheEcran>(p => p.Add(c => c.ProjetId, ProjetId).Add(c => c.EcranId, Ecran1));

    [Fact]
    public void L_inventaire_liste_les_ecrans_avec_badge_libelle_et_icone()
    {
        _ecrans = [Ecran(Ecran1, 1, "Liste des dossiers"), Ecran(Ecran2, 2, "Détail", statut: StatutDeEcran.Valide)];

        var cut = RendreListe();

        cut.WaitForAssertion(() => cut.FindAll("tbody tr").Should().HaveCount(2));
        cut.Find($"tr#ecr-{Ecran1} th a").TextContent.Should().Be("ECR-001");
        cut.Find($"tr#ecr-{Ecran2} .status-badge").TextContent.Should().Contain("Validé");
        cut.Find($"tr#ecr-{Ecran2} .status-badge i").GetAttribute("aria-hidden").Should().Be("true");
        cut.Find("#ecr-ajouter").Should().NotBeNull();
    }

    [Fact]
    public void L_inventaire_vide_affiche_un_etat_vide()
    {
        var cut = RendreListe();

        cut.WaitForAssertion(() => cut.Find(".empty-state .title").TextContent.Should().Be("Aucun écran"));
    }

    [Fact]
    public void Une_erreur_de_chargement_propose_de_reessayer()
    {
        _listeEnErreur = true;
        var cut = RendreListe();
        cut.WaitForAssertion(() => cut.Find(".empty-state[role=alert]").Should().NotBeNull());

        _listeEnErreur = false;
        _ecrans = [Ecran(Ecran1, 1, "Accueil")];
        cut.Find(".empty-state button").Click();

        cut.WaitForAssertion(() => cut.FindAll("tbody tr").Should().HaveCount(1));
    }

    [Fact]
    public void L_observateur_ne_voit_aucun_bouton_d_ecriture()
    {
        _peutEcrire = false;
        _ecrans = [Ecran(Ecran1, 1, "Accueil")];

        var cut = RendreListe();

        cut.WaitForAssertion(() => cut.FindAll("tbody tr").Should().HaveCount(1));
        cut.FindAll("#ecr-ajouter").Should().BeEmpty();
    }

    [Fact]
    public void La_vue_arbre_est_un_arbre_ARIA_par_module_avec_les_parcours()
    {
        _arborescence = new ArborescenceEcransDto([
            new ModuleEcransDto("Dossiers", [new NoeudEcranDto(Ecran1, 1, "Liste", TypeDeEcran.Liste, StatutDeEcran.Brouillon, [new LienParcoursDto(Guid.NewGuid(), "Ouvrir", Ecran2)]),
                new NoeudEcranDto(Ecran2, 2, "Détail", TypeDeEcran.Detail, StatutDeEcran.Brouillon, [])]),
        ]);
        var cut = RendreListe();
        cut.WaitForAssertion(() => cut.Find("#ecr-vue-arbre"));

        cut.Find("#ecr-vue-arbre").Click();

        cut.WaitForAssertion(() => cut.Find("ul[role=tree]").Should().NotBeNull());
        var items = cut.FindAll("[role=treeitem]");
        items.Should().HaveCount(4); // module + 2 écrans + 1 parcours
        items[0].GetAttribute("aria-level").Should().Be("1");
        items[0].GetAttribute("aria-expanded").Should().Be("true");
        items.Count(i => i.GetAttribute("tabindex") == "0").Should().Be(1, "tabindex itinérant");
        cut.Find("#ecr-vue-arbre").GetAttribute("aria-pressed").Should().Be("true");

        items[0].KeyDown(new Microsoft.AspNetCore.Components.Web.KeyboardEventArgs { Key = "ArrowLeft" }); // replie le module
        cut.WaitForAssertion(() => cut.FindAll("[role=treeitem]").Should().HaveCount(1));
    }

    [Fact]
    public void La_fiche_affiche_les_champs_ordonnes_et_les_contraintes_heritees_en_lecture_seule()
    {
        var cut = RendreFiche();

        cut.WaitForAssertion(() => cut.FindAll("table.ecr-champs tbody tr").Should().HaveCount(3));
        cut.FindAll("table.ecr-champs tbody tr th").Select(t => t.TextContent).Should().Equal("Libellé a", "Libellé b", "Libellé c");
        var premier = cut.Find("#champ-a");
        premier.TextContent.Should().Contain("Obligatoire").And.Contain("hérité de l'attribut").And.Contain("max 40 caractères");
        cut.Find("#champ-b").TextContent.Should().NotContain("hérité");
        cut.Find("ol.wireframe").Children.Should().HaveCount(3);
        cut.Find("#action-" + _fiche.Actions[0].Id).TextContent.Should().Contain("Ouvrir");
    }

    [Fact]
    public void Le_bouton_descendre_envoie_le_nouvel_ordre_et_le_premier_champ_ne_peut_pas_monter()
    {
        var cut = RendreFiche();
        cut.WaitForAssertion(() => cut.FindAll("#champ-a").Should().HaveCount(1));
        cut.Find("#champ-a .ecr-monter").HasAttribute("disabled").Should().BeTrue();

        cut.Find("#champ-a .ecr-descendre").Click();

        cut.WaitForAssertion(() => _requetes.Should().Contain(r => r.Methode == HttpMethod.Put && r.Url.EndsWith("/champs/ordre", StringComparison.Ordinal)));
        var corps = _requetes.Last(r => r.Url.EndsWith("/champs/ordre", StringComparison.Ordinal)).Corps!;
        JsonSerializer.Deserialize<ReordonnerChampsDto>(corps, Web)!.ChampIds.Should().Equal(ChampB, ChampA, ChampC);
    }

    [Fact]
    public void Le_glisser_deposer_d_un_champ_avant_un_autre_reordonne()
    {
        var cut = RendreFiche();
        cut.WaitForAssertion(() => cut.FindAll("#champ-c").Should().HaveCount(1));

        cut.Find("#champ-c").DragStart();
        cut.Find("#champ-a").Drop();

        cut.WaitForAssertion(() => _requetes.Should().Contain(r => r.Url.EndsWith("/champs/ordre", StringComparison.Ordinal)));
        JsonSerializer.Deserialize<ReordonnerChampsDto>(_requetes.Last(r => r.Url.EndsWith("/champs/ordre", StringComparison.Ordinal)).Corps!, Web)!
            .ChampIds.Should().Equal(ChampC, ChampA, ChampB);
    }

    [Fact]
    public void Le_deplacement_sur_soi_meme_n_appelle_pas_le_serveur()
    {
        var cut = RendreFiche();
        cut.WaitForAssertion(() => cut.FindAll("#champ-b").Should().HaveCount(1));

        cut.Find("#champ-b").DragStart();
        cut.Find("#champ-b").Drop();

        _requetes.Should().NotContain(r => r.Url.EndsWith("/champs/ordre", StringComparison.Ordinal));
    }

    [Fact]
    public void Le_bouton_creer_depuis_l_entite_n_est_actif_qu_avec_une_entite_liee()
    {
        var cut = RendreFiche();
        cut.WaitForAssertion(() => cut.Find("#ecr-depuis-entite").HasAttribute("disabled").Should().BeTrue());

        _fiche = Fiche(Entite1);
        var avecEntite = RendreFiche();
        avecEntite.WaitForAssertion(() => avecEntite.Find("#ecr-depuis-entite").HasAttribute("disabled").Should().BeFalse());
        avecEntite.Find("#ecr-depuis-entite").Click();

        avecEntite.WaitForAssertion(() => _requetes.Should().Contain(r => r.Methode == HttpMethod.Post && r.Url.EndsWith($"/champs/depuis-entite/{Entite1}", StringComparison.Ordinal)));
    }

    [Fact]
    public void L_observateur_ne_voit_ni_bouton_d_ecriture_ni_poignee_de_deplacement_sur_la_fiche()
    {
        _peutEcrire = false;

        var cut = RendreFiche();

        cut.WaitForAssertion(() => cut.FindAll("#champ-a").Should().HaveCount(1));
        cut.FindAll("#ecr-modifier, #ecr-champ-ajouter, #ecr-depuis-entite, .ecr-monter, .ecr-descendre, .ecr-champ-supprimer, #ecr-action-ajouter").Should().BeEmpty();
        cut.Find("#champ-a").HasAttribute("draggable").Should().BeFalse();
    }

    [Fact]
    public void Une_fiche_introuvable_affiche_une_erreur_avec_reessayer()
    {
        var cut = Render<FicheEcran>(p => p.Add(c => c.ProjetId, ProjetId).Add(c => c.EcranId, Guid.NewGuid()));

        cut.WaitForAssertion(() => cut.Find(".empty-state[role=alert] button").TextContent.Should().Be("Réessayer"));
    }

    [Fact]
    public void Deplacer_et_decaler_calculent_un_ordre_dense()
    {
        Guid[] ids = [ChampA, ChampB, ChampC];

        ApparenceEcrans.Deplacer(ids, ChampC, ChampA).Should().Equal(ChampC, ChampA, ChampB);
        ApparenceEcrans.Deplacer(ids, ChampA, null).Should().Equal(ChampB, ChampC, ChampA);
        ApparenceEcrans.Decaler(ids, ChampB, -1).Should().Equal(ChampB, ChampA, ChampC);
        ApparenceEcrans.Decaler(ids, ChampA, -1).Should().Equal(ids, "le premier ne monte pas");
        ApparenceEcrans.Decaler(ids, ChampC, 1).Should().Equal(ids, "le dernier ne descend pas");
    }
}
