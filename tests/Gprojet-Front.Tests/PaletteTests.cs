using System.Net;
using System.Text;
using System.Text.Json;
using Bunit;
using FluentAssertions;
using Gprojet.Backend.Contracts.Commun;
using Gprojet.Front.Api;
using Gprojet.Front.Components;
using Gprojet.Front.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;

namespace Gprojet.Front.Tests;

/// <summary>Palette de commandes (Ctrl+K) : dialogue ARIA, combobox/listbox, pilotage au clavier, recherche serveur, états erreur et vide, raccourcis.</summary>
[Trait("Category", "Palette")]
public sealed class PaletteTests : BunitContext
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private static readonly Guid ProjetId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    private sealed class ServeurFactice : HttpMessageHandler
    {
        public bool Panne { get; set; }

        public List<string> Requetes { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct)
        {
            Requetes.Add(r.RequestUri!.PathAndQuery);
            if (Panne)
            {
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.InternalServerError));
            }

            var corps = r.RequestUri.Query.Contains("q=zzz", StringComparison.Ordinal) ? []
                : new[] { new ResultatRechercheDto("PROJET", ProjetId, ProjetId, "PRJ-001 · Affecter les ressources", "Revoir l'affectation") };
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(JsonSerializer.Serialize(corps, Json), Encoding.UTF8, "application/json") });
        }
    }

    private readonly ServeurFactice _serveur = new();
    private int _fermetures;
    private int _raccourcis;

    public PaletteTests()
    {
        Services.AddLocalization();
        System.Globalization.CultureInfo.CurrentUICulture = System.Globalization.CultureInfo.GetCultureInfo("fr-MA");
        JSInterop.Mode = JSRuntimeMode.Loose;
        var http = new HttpClient(_serveur) { BaseAddress = new Uri("http://localhost/") };
        Services.AddSingleton(new RechercheService(new RechercheApiClient(http)));
    }

    private IRenderedComponent<PaletteCommandes> Rendre() =>
        Render<PaletteCommandes>(p => p
            .Add(c => c.OnFermer, EventCallback.Factory.Create(this, () => _fermetures++))
            .Add(c => c.OnRaccourcis, EventCallback.Factory.Create(this, () => _raccourcis++)));

    private static void Touche(IRenderedComponent<PaletteCommandes> cut, string touche) =>
        cut.Find("[role=dialog]").KeyDown(new KeyboardEventArgs { Key = touche });

    [Fact]
    public void Le_dialogue_est_modal_avec_combobox_et_listbox_et_piege_le_focus()
    {
        var cut = Rendre();

        var dialogue = cut.Find("[role=dialog]");
        dialogue.GetAttribute("aria-modal").Should().Be("true");
        dialogue.GetAttribute("aria-label").Should().Be("Recherche et commandes");
        var champ = cut.Find("input[role=combobox]");
        champ.GetAttribute("aria-controls").Should().Be("palette-liste");
        champ.GetAttribute("aria-autocomplete").Should().Be("list");
        cut.Find("ul#palette-liste").GetAttribute("role").Should().Be("listbox");
        cut.FindAll("[role=option]").Should().HaveCountGreaterThan(5, "sans saisie, toutes les commandes sont proposées");
        JSInterop.VerifyInvoke("gpDialogue.ouvrir");
        JSInterop.VerifyInvoke("gpPalette.garder");
        cut.Find("[role=status]").TextContent.Should().Contain("résultat");
    }

    [Fact]
    public void Les_fleches_deplacent_la_selection_en_boucle_et_mettent_a_jour_aria_activedescendant()
    {
        var cut = Rendre();
        var n = cut.FindAll("[role=option]").Count;
        cut.Find("input[role=combobox]").GetAttribute("aria-activedescendant").Should().Be("palette-opt-0");

        Touche(cut, "ArrowDown");
        cut.Find("input[role=combobox]").GetAttribute("aria-activedescendant").Should().Be("palette-opt-1");
        cut.FindAll("[role=option]")[1].GetAttribute("aria-selected").Should().Be("true");
        cut.FindAll("[role=option]")[0].GetAttribute("aria-selected").Should().Be("false");

        Touche(cut, "ArrowUp");
        Touche(cut, "ArrowUp");
        cut.Find("input[role=combobox]").GetAttribute("aria-activedescendant").Should().Be($"palette-opt-{n - 1}", "la liste boucle");
    }

    [Fact]
    public void Entree_ouvre_la_commande_choisie_et_ferme_la_palette()
    {
        var cut = Rendre();
        Touche(cut, "ArrowDown"); // 0 = Accueil, 1 = Mes tâches

        Touche(cut, "Enter");

        Services.GetRequiredService<NavigationManager>().Uri.Should().EndWith("/taches");
        _fermetures.Should().Be(1);
    }

    [Fact]
    public void Echap_ferme_la_palette()
    {
        var cut = Rendre();

        Touche(cut, "Escape");

        _fermetures.Should().Be(1);
    }

    [Fact]
    public void La_saisie_filtre_les_commandes_sans_appeler_le_serveur_sous_deux_caracteres()
    {
        var cut = Rendre();

        cut.Find("input[role=combobox]").Input("t");
        _serveur.Requetes.Should().BeEmpty("la saisie d'un caractère ne part pas au serveur");
        cut.Find("input[role=combobox]").Input("raccour");

        cut.FindAll("[role=option]").Should().ContainSingle().Which.TextContent.Should().Contain("raccourcis");
    }

    [Fact]
    public void Une_saisie_de_deux_caracteres_ou_plus_affiche_les_resultats_du_perimetre_et_Entree_ouvre_le_projet()
    {
        var cut = Rendre();

        cut.Find("input[role=combobox]").Input("affectation");

        cut.WaitForAssertion(() => cut.FindAll("[role=option]").Should().ContainSingle(o => o.TextContent.Contains("PRJ-001")));
        _serveur.Requetes.Should().ContainSingle().Which.Should().Contain("q=affectation");
        cut.Find("[role=option]").TextContent.Should().Contain("Projet").And.Contain("Revoir l'affectation");
        Touche(cut, "Enter");
        Services.GetRequiredService<NavigationManager>().Uri.Should().EndWith($"/projets/{ProjetId}");
    }

    [Fact]
    public void Aucun_resultat_est_annonce_dans_la_region_status()
    {
        var cut = Rendre();

        cut.Find("input[role=combobox]").Input("zzz");

        cut.WaitForAssertion(() => cut.Find("[role=status]").TextContent.Should().Contain("Aucun résultat"));
        cut.FindAll("[role=option]").Should().BeEmpty();
    }

    [Fact]
    public void Une_panne_du_serveur_affiche_un_message_sans_casser_la_palette()
    {
        _serveur.Panne = true;
        var cut = Rendre();

        cut.Find("input[role=combobox]").Input("affectation");

        cut.WaitForAssertion(() => cut.Find("[role=status]").TextContent.Should().Contain("indisponible"));
    }

    [Fact]
    public void La_commande_raccourcis_demande_l_ouverture_de_l_aide()
    {
        var cut = Rendre();
        cut.Find("input[role=combobox]").Input("raccourcis");

        Touche(cut, "Enter");

        _raccourcis.Should().Be(1);
        _fermetures.Should().Be(0, "l'hôte remplace la palette par l'aide");
    }

    [Fact]
    public void Le_dialogue_des_raccourcis_documente_les_touches()
    {
        var cut = Render<DialogueRaccourcis>();

        cut.Find("[role=dialog]").GetAttribute("aria-modal").Should().Be("true");
        cut.FindAll("kbd").Select(k => k.TextContent).Should().Contain(["Ctrl", "K", "?", "Échap", "Entrée"]);
    }
}
