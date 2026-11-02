using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Bunit;
using FluentAssertions;
using Gprojet.Backend.Contracts.Modelisation;
using Gprojet.Front.Api;
using Gprojet.Front.Components;
using Gprojet.Front.Models.Modelisation;
using Gprojet.Front.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Gprojet.Front.Tests;

/// <summary>
/// Enveloppe du canevas de l'éditeur MCD / classes (P10-T07) : JS interop en mode strict, initialisation avec les nœuds et liens calculés,
/// gestes du canevas (glisser, lien entre deux entités) traduits en appels de l'API, lecture seule et états chargement / vide / erreur.
/// </summary>
[Trait("Category", "Modelisation")]
public sealed class EditeurDiagrammeTests : BunitContext
{
    private sealed class Simule(Func<HttpRequestMessage, string?, Task<HttpResponseMessage>> f) : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct) =>
            await f(r, r.Content is null ? null : await r.Content.ReadAsStringAsync(ct));
    }

    private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);
    private static readonly Guid ProjetId = Guid.NewGuid();
    private static readonly Guid ModeleId = Guid.NewGuid();
    private static readonly Guid DiagrammeId = Guid.NewGuid();
    private static readonly Guid ModuleId = Guid.NewGuid();
    private static readonly Guid Client = Guid.NewGuid();
    private static readonly Guid Facture = Guid.NewGuid();
    private static readonly Guid ElClient = Guid.NewGuid();
    private static readonly Guid ElFacture = Guid.NewGuid();

    private readonly List<(HttpMethod Methode, string Url, string? Corps)> _requetes = [];
    private readonly List<AssociationDto> _associations = [];
    private List<ElementDiagrammeDto> _elements =
    [
        new(ElClient, DiagrammeId, TypeElementDiagrammeDto.Entite, Client, 100, 80, null, null, 7),
        new(ElFacture, DiagrammeId, TypeElementDiagrammeDto.Entite, Facture, 400, 80, null, null, 8),
    ];

    private HttpStatusCode _statutLecture = HttpStatusCode.OK;
    private HttpStatusCode _statutDeplacement = HttpStatusCode.OK;
    private TaskCompletionSource? _bloquer;

    public EditeurDiagrammeTests()
    {
        CultureInfo.CurrentUICulture = CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-MA");
        Services.AddLocalization();
        Services.AddLogging();
        JSInterop.Mode = JSRuntimeMode.Strict;
        JSInterop.SetupVoid("gpDiagrammes.dessiner", _ => true);
        JSInterop.SetupVoid("gpDiagrammes.modeLien", _ => true);
        JSInterop.SetupVoid("gpDiagrammes.liberer", _ => true);
        JSInterop.SetupVoid("gpDialogue.ouvrir", _ => true);
        JSInterop.SetupVoid("gpDialogue.fermer", _ => true);
        Services.AddSingleton<ChargementService>();
        Services.AddSingleton<NotificationUiService>();
        Services.AddSingleton<GestionnaireErreursUi>();
        HttpClient Http() => new(new Simule(RepondreAsync)) { BaseAddress = new Uri("http://localhost/") };
        Services.AddSingleton(new ModelisationApiClient(Http()));
        Services.AddSingleton(new DiagrammesApiClient(Http()));
        Services.AddSingleton<EditeurDiagrammeService>();
    }

    private static string Racine => $"/api/projets/{ProjetId}/modeles/{ModeleId}";

    private static EntiteDto Entite(Guid id, string nom) =>
        new(id, ModuleId, null, nom, nom.ToLowerInvariant(), nom.ToLowerInvariant() + "s", null, null, StereotypeDto.Entite, false, null, true, true, true, true, true, true, null, 1);

    private static HttpResponseMessage Json<T>(T valeur, HttpStatusCode statut = HttpStatusCode.OK) =>
        new(statut) { Content = JsonContent.Create(valeur, options: Web) };

    private async Task<HttpResponseMessage> RepondreAsync(HttpRequestMessage r, string? corps)
    {
        _requetes.Add((r.Method, r.RequestUri!.AbsolutePath, corps));
        if (_bloquer is not null)
        {
            await _bloquer.Task;
        }

        var chemin = r.RequestUri.AbsolutePath;
        if (r.Method == HttpMethod.Put && chemin.EndsWith("/position", StringComparison.Ordinal))
        {
            if (_statutDeplacement != HttpStatusCode.OK)
            {
                return Json(new { title = "Conflit", status = 409, detail = "Modifié entre-temps." }, _statutDeplacement);
            }

            var p = JsonSerializer.Deserialize<PositionElementDto>(corps!, Web)!;
            var el = _elements.Single(e => chemin.Contains(e.Id.ToString(), StringComparison.Ordinal)) with { X = p.X, Y = p.Y, Version = p.Version + 1 };
            _elements = [.. _elements.Where(e => e.Id != el.Id), el];
            return Json(el);
        }

        if (r.Method == HttpMethod.Post && chemin.EndsWith("/liens", StringComparison.Ordinal))
        {
            var lien = JsonSerializer.Deserialize<SaisieLienDiagrammeDto>(corps!, Web)!;
            var id = Guid.NewGuid();
            var association = new AssociationDto(id, ModeleId, lien.Association.Nom, lien.Association.NomTechnique, NatureAssociationDto.Association, RegleSuppressionDto.Restrict, null, 1,
                [
                    new PatteDto(Guid.NewGuid(), id, lien.Source.EntiteId, lien.Source.CardMin, lien.Source.CardMax, null, null, true, 1, 1),
                    new PatteDto(Guid.NewGuid(), id, lien.Cible.EntiteId, lien.Cible.CardMin, lien.Cible.CardMax, null, null, true, 2, 1),
                ]);
            var element = new ElementDiagrammeDto(Guid.NewGuid(), DiagrammeId, TypeElementDiagrammeDto.Association, id, lien.X, lien.Y, null, null, 1);
            _associations.Add(association);
            return Json(new LienDiagrammeDto(association, element), HttpStatusCode.Created);
        }

        if (_statutLecture != HttpStatusCode.OK)
        {
            return new HttpResponseMessage(_statutLecture);
        }

        return chemin switch
        {
            _ when chemin == $"{Racine}/diagrammes/{DiagrammeId}" => Json(new DiagrammeDto(DiagrammeId, ModeleId, TypeDiagrammeDto.Mcd, "Ventes", 3, _elements)),
            _ when chemin == $"{Racine}/modules" => Json(new[] { new ModuleDto(ModuleId, ModeleId, "VEN", "Ventes", "ventes", "Acme.Ventes", 1, 1) }),
            _ when chemin == $"{Racine}/entites" => Json(new[] { Entite(Client, "Client"), Entite(Facture, "Facture") }),
            _ when chemin == $"{Racine}/associations" => Json(_associations),
            _ when chemin == $"{Racine}/entites/{Client}/attributs" => Json(new[]
            {
                new AttributDto(Guid.NewGuid(), Client, null, null, "Id", "id", null, TypeLogiqueDto.Uuid, null, null, null, true, true, true, false, null,
                    VisibiliteDto.Public, null, null, null, null, true, false, true, 1, 1),
            }),
            _ when chemin.EndsWith("/attributs", StringComparison.Ordinal) => Json(Array.Empty<AttributDto>()),
            _ => new HttpResponseMessage(HttpStatusCode.NotFound),
        };
    }

    private IRenderedComponent<EditeurDiagramme> Rendre(bool peutEcrire = true, StatutModeleDto statut = StatutModeleDto.Brouillon) =>
        Render<EditeurDiagramme>(p => p
            .Add(c => c.ProjetId, ProjetId).Add(c => c.ModeleId, ModeleId).Add(c => c.DiagrammeId, DiagrammeId)
            .Add(c => c.PeutEcrire, peutEcrire).Add(c => c.StatutModele, statut));

    private IReadOnlyList<JSRuntimeInvocation> Dessins => JSInterop.Invocations["gpDiagrammes.dessiner"];

    [Fact]
    public void L_initialisation_transmet_les_noeuds_les_liens_les_options_et_la_reference_dotnet()
    {
        var cut = Rendre();
        cut.WaitForAssertion(() => JSInterop.VerifyInvoke("gpDiagrammes.dessiner"));

        var appel = Dessins[^1];
        var noeuds = (IReadOnlyList<NoeudDiagramme>)appel.Arguments[1]!;
        noeuds.Select(n => (n.Id, n.Forme, n.X, n.Y)).Should().BeEquivalentTo([(ElClient.ToString(), "entite", 100m, 80m), (ElFacture.ToString(), "entite", 400m, 80m)]);
        noeuds.Single(n => n.Id == ElClient.ToString()).Libelle.Should().Be("Client\n—\n# id");
        ((IReadOnlyList<LienDiagramme>)appel.Arguments[2]!).Should().BeEmpty();
        JsonSerializer.Serialize(appel.Arguments[3], Web).Should().Be("""{"lectureSeule":false,"modeLien":false}""");
        appel.Arguments[4].Should().NotBeNull("référence .NET pour les rappels du canevas");
        cut.Find(".gp-diagramme").GetAttribute("role").Should().Be("img");
        cut.Find(".gp-diagramme").GetAttribute("dir").Should().Be("ltr");
        cut.FindAll("#md-entites tbody th").Select(t => t.TextContent).Should().Equal("Client", "Facture");
    }

    [Fact]
    public async Task Un_element_deplace_appelle_le_PUT_de_position_sans_redessiner()
    {
        var cut = Rendre();
        cut.WaitForAssertion(() => JSInterop.VerifyInvoke("gpDiagrammes.dessiner"));
        var dessins = Dessins.Count;

        await cut.InvokeAsync(() => cut.Instance.SurDeplacementAsync(ElClient.ToString(), 250.5m, 120m));

        var put = _requetes.Single(q => q.Methode == HttpMethod.Put);
        put.Url.Should().Be($"{Racine}/diagrammes/{DiagrammeId}/elements/{ElClient}/position");
        JsonSerializer.Deserialize<PositionElementDto>(put.Corps!, Web).Should().Be(new PositionElementDto(250.5m, 120m, null, null, 7));
        Dessins.Count.Should().Be(dessins, "le canevas montre déjà la nouvelle position");
        cut.WaitForAssertion(() => cut.FindAll("#md-entites input")[0].GetAttribute("value").Should().Be("250.5"));

        // Le déplacement suivant porte le jeton de concurrence renvoyé par le serveur.
        await cut.InvokeAsync(() => cut.Instance.SurDeplacementAsync(ElClient.ToString(), 260m, 120m));
        JsonSerializer.Deserialize<PositionElementDto>(_requetes.Last(q => q.Methode == HttpMethod.Put).Corps!, Web)!.Version.Should().Be(8);
    }

    [Fact]
    public async Task Un_deplacement_refuse_est_signale_et_le_canevas_est_redessine_a_la_position_enregistree()
    {
        var cut = Rendre();
        cut.WaitForAssertion(() => JSInterop.VerifyInvoke("gpDiagrammes.dessiner"));
        var dessins = Dessins.Count;
        _statutDeplacement = HttpStatusCode.Conflict;

        await cut.InvokeAsync(() => cut.Instance.SurDeplacementAsync(ElClient.ToString(), 999m, 999m));

        Services.GetRequiredService<NotificationUiService>().Messages.Should().ContainSingle(m => m.Type == TypeNotification.Erreur);
        cut.WaitForAssertion(() => Dessins.Count.Should().Be(dessins + 1));
        ((IReadOnlyList<NoeudDiagramme>)Dessins[^1].Arguments[1]!).Single(n => n.Id == ElClient.ToString()).X.Should().Be(100m);
    }

    [Fact]
    public async Task Un_lien_trace_entre_deux_entites_ouvre_le_formulaire_puis_cree_l_association_et_ses_pattes()
    {
        var cut = Rendre();
        cut.WaitForAssertion(() => JSInterop.VerifyInvoke("gpDiagrammes.dessiner"));

        await cut.InvokeAsync(() => cut.Instance.SurLienDemandeAsync(ElClient.ToString(), ElFacture.ToString()));

        cut.Find("#md-lien-source").GetAttribute("value").Should().Be(Client.ToString());
        cut.Find("#md-lien-cible").GetAttribute("value").Should().Be(Facture.ToString());
        cut.Find("#md-lien-nom").Change("Passe");
        cut.Find("#md-lien-technique").Change("passe");
        cut.Find("#md-lien-source-max").Change(nameof(CardinaliteMaxDto.N));
        cut.Find("#md-lien-cible-min").Change("1");
        cut.Find("#md-lien-cible-max").Change(nameof(CardinaliteMaxDto.Un));
        cut.Find("form").Submit();

        cut.WaitForAssertion(() => _requetes.Should().Contain(q => q.Methode == HttpMethod.Post));
        var post = _requetes.Single(q => q.Methode == HttpMethod.Post);
        post.Url.Should().Be($"{Racine}/diagrammes/{DiagrammeId}/liens");
        var dto = JsonSerializer.Deserialize<SaisieLienDiagrammeDto>(post.Corps!, Web)!;
        dto.Association.NomTechnique.Should().Be("passe");
        (dto.Source.EntiteId, dto.Source.CardMin, dto.Source.CardMax).Should().Be((Client, (short)0, CardinaliteMaxDto.N));
        (dto.Cible.EntiteId, dto.Cible.CardMin, dto.Cible.CardMax).Should().Be((Facture, (short)1, CardinaliteMaxDto.Un));
        (dto.X, dto.Y).Should().Be((250m, 80m), "placée au milieu des deux entités");

        // Dialogue fermé, canevas redessiné avec l'association (ovale MCD) et ses deux pattes cardinalisées.
        cut.WaitForAssertion(() => cut.FindAll("[role=dialog]").Should().BeEmpty());
        cut.WaitForAssertion(() => ((IReadOnlyList<LienDiagramme>)Dessins[^1].Arguments[2]!).Should().HaveCount(2));
        ((IReadOnlyList<LienDiagramme>)Dessins[^1].Arguments[2]!).Select(l => l.LibelleSource).Should().BeEquivalentTo(["0,N", "1,1"]);
        ((IReadOnlyList<NoeudDiagramme>)Dessins[^1].Arguments[1]!).Should().Contain(n => n.Forme == "association" && n.Libelle == "Passe");
        cut.Find("#md-associations tbody th").TextContent.Should().Be("Passe");
    }

    [Fact]
    public void Le_formulaire_de_lien_refuse_un_nom_technique_invalide_sans_appeler_l_API()
    {
        var cut = Rendre();
        cut.WaitForAssertion(() => cut.Find("#md-nouveau-lien"));
        cut.Find("#md-nouveau-lien").Click();
        cut.Find("#md-lien-nom").Change("Passe");
        cut.Find("#md-lien-technique").Change("Pas-Snake");
        cut.Find("form").Submit();

        cut.FindAll(".validation-message").Should().NotBeEmpty();
        _requetes.Should().NotContain(q => q.Methode == HttpMethod.Post);
    }

    [Fact]
    public async Task En_lecture_seule_le_canevas_est_fige_et_aucune_ecriture_n_est_proposee()
    {
        var cut = Rendre(peutEcrire: false);
        cut.WaitForAssertion(() => JSInterop.VerifyInvoke("gpDiagrammes.dessiner"));

        JsonSerializer.Serialize(Dessins[^1].Arguments[3], Web).Should().Contain("\"lectureSeule\":true");
        cut.FindAll("[role=toolbar]").Should().BeEmpty();
        cut.FindAll("#md-entites input").Should().BeEmpty();
        cut.Find(".md-bandeau").TextContent.Should().Contain("Lecture seule");

        await cut.InvokeAsync(() => cut.Instance.SurDeplacementAsync(ElClient.ToString(), 1m, 1m));
        await cut.InvokeAsync(() => cut.Instance.SurLienDemandeAsync(ElClient.ToString(), ElFacture.ToString()));
        _requetes.Should().OnlyContain(q => q.Methode == HttpMethod.Get);
        cut.FindAll("[role=dialog]").Should().BeEmpty();
    }

    [Fact]
    public void Un_modele_valide_garde_la_mise_en_page_mais_pas_la_semantique()
    {
        var cut = Rendre(statut: StatutModeleDto.Valide);
        cut.WaitForAssertion(() => JSInterop.VerifyInvoke("gpDiagrammes.dessiner"));

        JsonSerializer.Serialize(Dessins[^1].Arguments[3], Web).Should().Contain("\"lectureSeule\":false");
        cut.FindAll("#md-nouvelle-entite, #md-nouveau-lien, #md-mode-lien").Should().BeEmpty();
        cut.FindAll("#md-entites input").Should().HaveCount(4);
    }

    [Fact]
    public void Le_mode_lien_est_bascule_dans_le_canevas()
    {
        var cut = Rendre();
        cut.WaitForAssertion(() => cut.Find("#md-mode-lien"));
        cut.Find("#md-mode-lien").Click();

        JSInterop.VerifyInvoke("gpDiagrammes.modeLien").Arguments[1].Should().Be(true);
        cut.Find("#md-mode-lien").GetAttribute("aria-pressed").Should().Be("true");
    }

    [Fact]
    public void Etats_chargement_erreur_et_vide()
    {
        _bloquer = new TaskCompletionSource();
        var cut = Rendre();
        cut.Find("[role=status]").TextContent.Should().NotBeEmpty();
        _statutLecture = HttpStatusCode.InternalServerError;
        _bloquer.SetResult();
        cut.WaitForAssertion(() => cut.Find("[role=alert]"));
        cut.Find("[role=alert] button").TextContent.Should().NotBeEmpty();
        JSInterop.Invocations["gpDiagrammes.dessiner"].Should().BeEmpty();

        // Réessayer sur un diagramme sans élément : état vide, pas de canevas.
        _bloquer = null;
        _statutLecture = HttpStatusCode.OK;
        _elements = [];
        cut.Find("[role=alert] button").Click();
        cut.WaitForAssertion(() => cut.Find(".empty-state .title").TextContent.Should().Be("Aucune entité sur ce diagramme"));
        cut.FindAll(".gp-diagramme").Should().BeEmpty();
        JSInterop.Invocations["gpDiagrammes.dessiner"].Should().BeEmpty();
    }
}
