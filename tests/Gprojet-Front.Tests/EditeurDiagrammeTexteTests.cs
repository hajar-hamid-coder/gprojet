using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Bunit;
using Bunit.Rendering;
using FluentAssertions;
using Gprojet.Backend.Contracts.Modelisation;
using Gprojet.Front.Api;
using Gprojet.Front.Components;
using Gprojet.Front.Models.Modelisation;
using Gprojet.Front.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;

namespace Gprojet.Front.Tests;

/// <summary>
/// Éditeur textuel des diagrammes documentaires (P10-T08), moteur Mermaid simulé derrière l'interop : l'aperçu suit le texte (anti-rebond),
/// une erreur de syntaxe s'affiche dans l'encart sans casser la page ni perdre le dernier rendu valide, PlantUML sans aperçu,
/// liens vers des tickets, enregistrement et suppression.
/// </summary>
[Trait("Category", "Modelisation")]
public sealed class EditeurDiagrammeTexteTests : BunitContext
{
    private sealed class Simule(Func<HttpRequestMessage, string?, Task<HttpResponseMessage>> f) : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct) =>
            await f(r, r.Content is null ? null : await r.Content.ReadAsStringAsync(ct));
    }

    private const string Valide = "sequenceDiagram\n A->>B: salut";
    private const string Invalide = "sequenceDiagram\n A->>";

    private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);
    private static readonly Guid ProjetId = Guid.NewGuid();
    private static readonly Guid ModeleId = Guid.NewGuid();
    private static readonly Guid DiagrammeId = Guid.NewGuid();
    private static readonly Guid TicketA = Guid.NewGuid();
    private static readonly Guid TicketB = Guid.NewGuid();

    private readonly List<(HttpMethod Methode, string Url, string? Corps)> _requetes = [];
    private LangageDiagrammeDto _langage = LangageDiagrammeDto.Mermaid;
    private string _texte = Valide;

    public EditeurDiagrammeTexteTests()
    {
        CultureInfo.CurrentUICulture = CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-MA");
        Services.AddLocalization();
        Services.AddLogging();
        JSInterop.Mode = JSRuntimeMode.Strict;
        JSInterop.SetupVoid("gpMermaid.vider", _ => true);
        JSInterop.SetupVoid("gpDialogue.ouvrir", _ => true);
        JSInterop.SetupVoid("gpDialogue.fermer", _ => true);
        Services.AddSingleton<ChargementService>();
        Services.AddSingleton<NotificationUiService>();
        Services.AddSingleton<GestionnaireErreursUi>();
        HttpClient Http() => new(new Simule(RepondreAsync)) { BaseAddress = new Uri("http://localhost/") };
        Services.AddSingleton(new DiagrammesApiClient(Http()));
        Services.AddSingleton(new PlanificationApiClient(Http()));
        Services.AddSingleton<DiagrammeTexteService>();
    }

    private static HttpResponseMessage Json<T>(T valeur, HttpStatusCode statut = HttpStatusCode.OK) =>
        new(statut) { Content = JsonContent.Create(valeur, options: Web) };

    private Task<HttpResponseMessage> RepondreAsync(HttpRequestMessage r, string? corps)
    {
        _requetes.Add((r.Method, r.RequestUri!.AbsolutePath, corps));
        var chemin = r.RequestUri.AbsolutePath;
        var url = $"/api/projets/{ProjetId}/modeles/{ModeleId}/diagrammes/{DiagrammeId}";
        HttpResponseMessage reponse = (r.Method.Method, chemin) switch
        {
            ("GET", _) when chemin == url => Json(new DiagrammeDto(DiagrammeId, ModeleId, TypeDiagrammeDto.Sequence, "Connexion", 5, [], _texte, _langage, [new(TypeCibleLienDiagrammeDto.Ticket, TicketA)])),
            ("GET", _) when chemin == $"/api/projets/{ProjetId}/tickets" => Json(new[]
            {
                new { id = TicketA, numero = "T-1", titre = "Premier" },
                new { id = TicketB, numero = "T-2", titre = "Second" },
            }),
            ("PUT", _) when chemin == url => Json(new DiagrammeDto(DiagrammeId, ModeleId, TypeDiagrammeDto.Sequence, "Connexion", 6, [])),
            ("DELETE", _) when chemin == url => new HttpResponseMessage(HttpStatusCode.NoContent),
            _ => new HttpResponseMessage(HttpStatusCode.NotFound),
        };
        return Task.FromResult(reponse);
    }

    private static ResultatRenduDiagramme Ok => new(true, null);

    /// <summary>Moteur simulé : le texte valide se rend, tout autre texte renvoie l'erreur de syntaxe.</summary>
    private void SimulerMoteur()
    {
        JSInterop.Setup<ResultatRenduDiagramme>("gpMermaid.rendre", i => (string?)i.Arguments[1] != Invalide).SetResult(Ok);
        JSInterop.Setup<ResultatRenduDiagramme>("gpMermaid.rendre", i => (string?)i.Arguments[1] == Invalide).SetResult(new(false, "Parse error on line 2"));
    }

    /// <summary>Interaction rejouée tant que le DOM de bUnit retarde sur un rendu d'arrière-plan (anti-rebond, fin d'interop) :
    /// l'élément est retrouvé à chaque essai, jamais conservé à travers un re-rendu.</summary>
    private static void Agir(IRenderedComponent<EditeurDiagrammeTexte> cut, Action action)
    {
        var limite = DateTime.UtcNow.AddSeconds(10);
        while (true)
        {
            try
            {
                cut.InvokeAsync(action).GetAwaiter().GetResult();
                return;
            }
            catch (UnknownEventHandlerIdException) when (DateTime.UtcNow < limite)
            {
                cut.Render(); // rafraîchit le DOM de bUnit qui retarde sur le moteur de rendu
            }
        }
    }

    private IReadOnlyList<JSRuntimeInvocation> Rendus => JSInterop.Invocations["gpMermaid.rendre"];

    private IRenderedComponent<EditeurDiagrammeTexte> Rendre(bool peutEcrire = true, StatutModeleDto statut = StatutModeleDto.Brouillon, Action? surSupprime = null) =>
        Render<EditeurDiagrammeTexte>(p => p
            .Add(c => c.ProjetId, ProjetId).Add(c => c.ModeleId, ModeleId).Add(c => c.DiagrammeId, DiagrammeId)
            .Add(c => c.PeutEcrire, peutEcrire).Add(c => c.StatutModele, statut).Add(c => c.DelaiApercuMs, 30)
            .Add(c => c.OnSupprime, EventCallback.Factory.Create(this, () => surSupprime?.Invoke())));

    [Fact]
    public void L_apercu_est_rendu_a_l_ouverture_avec_le_texte_enregistre()
    {
        SimulerMoteur();
        var cut = Rendre();

        cut.WaitForAssertion(() => Rendus.Should().ContainSingle());
        Rendus[0].Arguments[1].Should().Be(Valide);
        cut.Find("textarea").GetAttribute("dir").Should().Be("ltr");
        cut.Find(".md-apercu").GetAttribute("role").Should().Be("img");
        cut.Find("#mt-erreur-syntaxe").TextContent.Trim().Should().BeEmpty();
    }

    [Fact]
    public async Task L_apercu_se_met_a_jour_au_changement_de_texte_apres_l_anti_rebond()
    {
        SimulerMoteur();
        var cut = Rendre();
        cut.WaitForAssertion(() => Rendus.Should().ContainSingle());

        // Trois frappes rapprochées : un seul rendu, avec le dernier texte.
        foreach (var texte in new[] { "flowchart TD\n A", "flowchart TD\n A-->", "flowchart TD\n A-->B" })
        {
            Agir(cut, () => cut.Find("textarea").Input(texte));
        }

        cut.WaitForAssertion(() => Rendus.Should().HaveCount(2));
        await Task.Delay(120);
        Rendus.Should().HaveCount(2, "l'anti-rebond regroupe les frappes");
        Rendus[1].Arguments[1].Should().Be("flowchart TD\n A-->B");
    }

    [Fact]
    public void Un_diagramme_invalide_affiche_l_erreur_sans_casser_la_page_ni_vider_le_dernier_rendu()
    {
        SimulerMoteur();
        var cut = Rendre();
        cut.WaitForAssertion(() => Rendus.Should().ContainSingle());

        Agir(cut, () => cut.Find("textarea").Input(Invalide));

        cut.WaitForAssertion(() => cut.Find("#mt-erreur-syntaxe .md-erreur-syntaxe").TextContent.Should().Contain("Parse error on line 2"));
        var encart = cut.Find("#mt-erreur-syntaxe");
        encart.GetAttribute("aria-live").Should().Be("polite");
        cut.Find("textarea").GetAttribute("aria-describedby").Should().Be("mt-erreur-syntaxe");
        cut.Find("textarea").GetAttribute("value").Should().Be(Invalide, "la saisie n'est pas perdue");
        cut.Find(".md-apercu").Should().NotBeNull("l'aperçu et son dernier rendu valide restent en place");
        JSInterop.Invocations["gpMermaid.vider"].Should().BeEmpty("le dernier rendu valide n'est pas effacé");
        cut.Find("#mt-enregistrer").Should().NotBeNull();

        // Texte corrigé : l'encart se vide.
        Agir(cut, () => cut.Find("textarea").Input(Valide));
        cut.WaitForAssertion(() => cut.FindAll("#mt-erreur-syntaxe .md-erreur-syntaxe").Should().BeEmpty());
    }

    [Fact]
    public void Un_moteur_indisponible_n_empeche_ni_l_edition_ni_l_enregistrement()
    {
        JSInterop.Setup<ResultatRenduDiagramme>("gpMermaid.rendre", _ => true).SetException(new JSException("chargement impossible"));
        var cut = Rendre();

        cut.WaitForAssertion(() => cut.Find("#mt-erreur-syntaxe .md-erreur-syntaxe").TextContent.Should().Contain("moteur d'aperçu"));
        Agir(cut, () => cut.Find("textarea").Input("flowchart TD\n A"));
        cut.Find("#mt-enregistrer").Should().NotBeNull();
    }

    [Fact]
    public void PlantUml_n_a_pas_d_apercu_et_le_dit_clairement()
    {
        _langage = LangageDiagrammeDto.PlantUml;
        _texte = "@startuml\nA -> B\n@enduml";
        var cut = Rendre();

        cut.WaitForAssertion(() => cut.Find(".md-apercu-absent").TextContent.Should().Contain("PlantUML").And.Contain("Java"));
        cut.FindAll(".md-apercu").Should().BeEmpty();
        Agir(cut, () => cut.Find("textarea").Input("@startuml\nA -> C\n@enduml"));
        Thread.Sleep(100);
        JSInterop.Invocations["gpMermaid.rendre"].Should().BeEmpty();
        cut.Find("textarea").GetAttribute("value").Should().Contain("A -> C");
    }

    [Fact]
    public void Le_changement_de_langage_vers_Mermaid_rend_l_apercu()
    {
        SimulerMoteur();
        _langage = LangageDiagrammeDto.Xml;
        var cut = Rendre();
        cut.WaitForAssertion(() => cut.Find(".md-apercu-absent"));

        Agir(cut, () => cut.Find("#mt-langage").Change(nameof(LangageDiagrammeDto.Mermaid)));

        cut.WaitForAssertion(() => Rendus.Should().ContainSingle());
    }

    [Fact]
    public void Un_observateur_lit_sans_pouvoir_modifier()
    {
        SimulerMoteur();
        var cut = Rendre(peutEcrire: false);

        cut.WaitForAssertion(() => cut.Find("textarea"));
        cut.Find("textarea").HasAttribute("readonly").Should().BeTrue();
        cut.FindAll("#mt-enregistrer, #mt-supprimer, #mt-lier").Should().BeEmpty();
        cut.Find(".md-bandeau").TextContent.Should().Contain("Lecture seule");
        cut.Find(".md-liens").TextContent.Should().Contain("T-1 — Premier");
    }

    [Fact]
    public void Les_liens_vers_des_tickets_s_ajoutent_se_retirent_et_partent_dans_le_PUT()
    {
        SimulerMoteur();
        var cut = Rendre();
        cut.WaitForAssertion(() => cut.Find("#mt-ticket"));

        // Seul le ticket non encore lié est proposé.
        cut.FindAll("#mt-ticket option").Select(o => o.GetAttribute("value")).Where(v => !string.IsNullOrEmpty(v)).Should().Equal(TicketB.ToString());
        Agir(cut, () => cut.Find("#mt-ticket").Change(TicketB.ToString()));
        Agir(cut, () => cut.Find("#mt-lier").Click());
        cut.FindAll(".md-liens li").Should().HaveCount(2);
        Agir(cut, () => cut.Find("form").Submit());

        cut.WaitForAssertion(() => _requetes.Should().Contain(q => q.Methode == HttpMethod.Put));
        var dto = JsonSerializer.Deserialize<SaisieDiagrammeDto>(_requetes.Single(q => q.Methode == HttpMethod.Put).Corps!, Web)!;
        dto.Version.Should().Be(5);
        dto.SourceTexte.Should().Be(Valide);
        dto.Langage.Should().Be(LangageDiagrammeDto.Mermaid);
        dto.Liens!.Select(l => l.Id).Should().BeEquivalentTo([TicketA, TicketB]);

        Agir(cut, () => cut.Find("button[aria-label^='Retirer le lien']").Click());
        cut.FindAll(".md-liens li").Should().HaveCount(1);
    }

    [Fact]
    public void La_suppression_demande_confirmation_puis_appelle_le_DELETE()
    {
        SimulerMoteur();
        var supprime = false;
        var cut = Rendre(surSupprime: () => supprime = true);
        cut.WaitForAssertion(() => cut.Find("#mt-supprimer"));
        Agir(cut, () => cut.Find("#mt-supprimer").Click());

        Agir(cut, () => cut.Find(".dialogue .toolbar-btn.primary").Click());

        cut.WaitForAssertion(() => supprime.Should().BeTrue());
        _requetes.Should().Contain(q => q.Methode == HttpMethod.Delete && q.Url.EndsWith(DiagrammeId.ToString(), StringComparison.Ordinal));
    }

    [Fact]
    public void Un_diagramme_introuvable_affiche_l_etat_d_erreur()
    {
        var cut = Render<EditeurDiagrammeTexte>(p => p
            .Add(c => c.ProjetId, ProjetId).Add(c => c.ModeleId, ModeleId).Add(c => c.DiagrammeId, Guid.NewGuid()).Add(c => c.PeutEcrire, true));

        cut.WaitForAssertion(() => cut.Find("[role=alert]").TextContent.Should().Contain("diagramme"));
        cut.Find("[role=alert] button").TextContent.Should().Contain("Réessayer");
    }
}
