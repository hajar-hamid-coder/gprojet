using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Bunit;
using FluentAssertions;
using Gprojet.Backend.Contracts.Modelisation;
using Gprojet.Front.Api;
using Gprojet.Front.Components;
using Gprojet.Front.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Gprojet.Front.Tests;

/// <summary>Versions, comparaison, circuit de validation et exports (P10-T09) : états, droits affichés, motif obligatoire, lisibilité sans la couleur.</summary>
[Trait("Category", "Modelisation")]
public sealed class VersionsModeleTests : BunitContext
{
    private sealed class Simule(Func<HttpRequestMessage, string?, HttpResponseMessage> f) : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct) =>
            f(r, r.Content is null ? null : await r.Content.ReadAsStringAsync(ct));
    }

    private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);
    private static readonly Guid ProjetId = Guid.NewGuid();
    private static readonly ModeleDto V1 = new(Guid.NewGuid(), ProjetId, "M", 1, StatutModeleDto.Valide, "A.B", null, 1);
    private static readonly ModeleDto V2 = new(Guid.NewGuid(), ProjetId, "M", 2, StatutModeleDto.Brouillon, "A.B", null, 1);

    private readonly List<(HttpMethod Methode, string Url, string? Corps)> _requetes = [];
    private EtatValidationModeleDto _droits = new(true, true);
    private List<ChangementModeleDto> _changements = [];
    private HttpStatusCode _statutComparaison = HttpStatusCode.OK;

    public VersionsModeleTests()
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
        HttpClient Http() => new(new Simule(Repondre)) { BaseAddress = new Uri("http://localhost/") };
        Services.AddSingleton(new ModelisationApiClient(Http()));
        Services.AddSingleton(new DiagrammesApiClient(Http()));
        Services.AddSingleton<VersionsModeleService>();
    }

    private static HttpResponseMessage Json<T>(T valeur, HttpStatusCode statut = HttpStatusCode.OK) => new(statut) { Content = JsonContent.Create(valeur, options: Web) };

    private HttpResponseMessage Repondre(HttpRequestMessage r, string? corps)
    {
        _requetes.Add((r.Method, r.RequestUri!.PathAndQuery, corps));
        var chemin = r.RequestUri.AbsolutePath;
        if (chemin.EndsWith("/validation", StringComparison.Ordinal))
        {
            return r.Method == HttpMethod.Get ? Json(_droits) : Json(V2 with { Statut = StatutModeleDto.EnValidation });
        }

        if (chemin.EndsWith("/comparer", StringComparison.Ordinal))
        {
            return _statutComparaison == HttpStatusCode.OK ? Json(_changements) : new HttpResponseMessage(_statutComparaison);
        }

        if (chemin.EndsWith("/export", StringComparison.Ordinal))
        {
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent([1, 2, 3]) };
        }

        return new HttpResponseMessage(HttpStatusCode.NotFound);
    }

    [Fact]
    public void Un_brouillon_se_soumet_et_la_transition_est_envoyee()
    {
        ModeleDto? recu = null;
        var cut = Render<CircuitValidationModele>(p => p.Add(c => c.ProjetId, ProjetId).Add(c => c.Modele, V2).Add(c => c.OnTransition, m => recu = m));
        cut.WaitForAssertion(() => cut.Find("#md-soumettre").HasAttribute("disabled").Should().BeFalse());

        cut.Find("#md-soumettre").Click();

        cut.WaitForAssertion(() => recu.Should().NotBeNull());
        recu!.Statut.Should().Be(StatutModeleDto.EnValidation);
        _requetes.Should().Contain(r => r.Methode == HttpMethod.Post && r.Corps!.Contains("EnValidation", StringComparison.Ordinal));
    }

    [Fact]
    public void Sans_droit_le_bouton_est_desactive_avec_son_explication()
    {
        _droits = new(false, false);
        var cut = Render<CircuitValidationModele>(p => p.Add(c => c.ProjetId, ProjetId).Add(c => c.Modele, V2));
        cut.WaitForAssertion(() => cut.Find("#md-soumettre").HasAttribute("disabled").Should().BeTrue());
        cut.Find("#md-circuit-pourquoi").TextContent.Should().Contain("chefs");
        cut.Find("#md-soumettre").GetAttribute("aria-describedby").Should().Be("md-circuit-pourquoi");
    }

    [Fact]
    public void Un_modele_valide_se_fige_ou_se_rouvre_avec_un_motif_obligatoire()
    {
        var cut = Render<CircuitValidationModele>(p => p.Add(c => c.ProjetId, ProjetId).Add(c => c.Modele, V1));
        cut.WaitForAssertion(() => cut.Find("#md-figer").HasAttribute("disabled").Should().BeFalse());

        cut.Find("#md-rouvrir").Click();
        cut.Find("form").Submit();

        cut.WaitForAssertion(() => cut.Find("[role=alert]").TextContent.Should().Contain("motivé"));
        _requetes.Should().NotContain(r => r.Methode == HttpMethod.Post);
        cut.Find("#md-motif").Change("Index manquant");
        cut.Find("form").Submit();
        cut.WaitForAssertion(() => _requetes.Should().Contain(r => r.Methode == HttpMethod.Post && r.Corps!.Contains("Index manquant", StringComparison.Ordinal)));
    }

    [Fact]
    public void Un_modele_fige_n_a_plus_d_action_et_dit_pourquoi()
    {
        var cut = Render<CircuitValidationModele>(p => p.Add(c => c.ProjetId, ProjetId).Add(c => c.Modele, V1 with { Statut = StatutModeleDto.Fige }));
        cut.WaitForAssertion(() => cut.Find("#md-circuit-pourquoi").TextContent.Should().Contain("définitif"));
        cut.FindAll(".md-circuit-actions button").Should().BeEmpty();
    }

    [Fact]
    public void La_comparaison_liste_les_changements_avec_icone_et_libelle()
    {
        _changements =
        [
            new(NatureChangementDto.Ajout, TypeElementComparaisonDto.Attribut, "VEN/client/age"),
            new(NatureChangementDto.Modification, TypeElementComparaisonDto.Entite, "VEN/facture", "nomPluriel", "factures", "factures2"),
        ];
        var cut = Render<ComparaisonVersions>(p => p.Add(c => c.ProjetId, ProjetId).Add(c => c.Modeles, [V2, V1]));

        cut.Find("#md-cmp-lancer").Click();

        cut.WaitForAssertion(() => cut.FindAll("tbody tr").Should().HaveCount(2));
        _requetes.Should().Contain(r => r.Url.Contains($"comparer?de={V1.Id}&vers={V2.Id}", StringComparison.Ordinal));
        var lignes = cut.FindAll("tbody tr");
        lignes[0].TextContent.Should().Contain("Ajout").And.Contain("VEN/client/age");
        lignes[0].QuerySelector("i.fa-plus").Should().NotBeNull();
        lignes[1].TextContent.Should().Contain("Modification").And.Contain("factures2");
        cut.Find(".md-cmp-resume").TextContent.Should().Contain("2 différence(s)");
    }

    [Fact]
    public void Deux_versions_identiques_donnent_l_etat_vide_et_une_erreur_est_affichee()
    {
        var cut = Render<ComparaisonVersions>(p => p.Add(c => c.ProjetId, ProjetId).Add(c => c.Modeles, [V2, V1]));
        cut.Find("#md-cmp-lancer").Click();
        cut.WaitForAssertion(() => cut.Find(".empty-state").TextContent.Should().Contain("Aucune différence"));

        _statutComparaison = HttpStatusCode.InternalServerError;
        cut.Find("#md-cmp-lancer").Click();
        cut.WaitForAssertion(() => cut.Find("[role=alert]").TextContent.Should().Contain("comparaison"));
    }

    [Fact]
    public void Une_seule_version_ne_se_compare_pas()
    {
        var cut = Render<ComparaisonVersions>(p => p.Add(c => c.ProjetId, ProjetId).Add(c => c.Modeles, [V1]));
        cut.Markup.Should().Contain("au moins deux versions");
        cut.FindAll("#md-cmp-lancer").Should().BeEmpty();
    }

    [Fact]
    public void L_export_pdf_telecharge_le_fichier_du_serveur()
    {
        JSInterop.SetupVoid("gpTelecharger", _ => true);
        var diagramme = new DiagrammeDto(Guid.NewGuid(), V2.Id, TypeDiagrammeDto.Mcd, "Schema ventes", 1, []);
        var cut = Render<ExportDiagramme>(p => p.Add(c => c.ProjetId, ProjetId).Add(c => c.ModeleId, V2.Id).Add(c => c.Diagramme, diagramme));

        cut.Find("#md-export-pdf").Click();

        cut.WaitForAssertion(() => JSInterop.Invocations["gpTelecharger"].Should().ContainSingle());
        JSInterop.Invocations["gpTelecharger"].Single().Arguments[0].Should().Be("Schema-ventes.pdf");
        _requetes.Should().Contain(r => r.Url.EndsWith("export?format=Pdf", StringComparison.Ordinal));
    }

    [Fact]
    public void Le_png_indisponible_affiche_un_message_sans_casser_la_page()
    {
        JSInterop.Setup<string?>("gpDiagrammes.png").SetResult(null);
        var diagramme = new DiagrammeDto(Guid.NewGuid(), V2.Id, TypeDiagrammeDto.Mcd, "S", 1, []);
        var cut = Render<ExportDiagramme>(p => p.Add(c => c.ProjetId, ProjetId).Add(c => c.ModeleId, V2.Id).Add(c => c.Diagramme, diagramme));

        cut.Find("#md-export-png").Click();

        cut.WaitForAssertion(() => cut.Find("[role=alert]").TextContent.Should().Contain("PNG"));
    }
}
