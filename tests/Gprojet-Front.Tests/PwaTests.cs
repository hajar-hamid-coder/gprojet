using System.Text.Json;
using System.Text.RegularExpressions;
using Bunit;
using FluentAssertions;
using Gprojet.Front.Components;
using Gprojet.Front.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Gprojet.Front.Tests;

/// <summary>PWA : manifeste valide, service worker (statique seulement, jamais d'API ni d'authentification), invitation discrète et fermable.</summary>
[Trait("Category", "Pwa")]
public sealed partial class PwaTests : BunitContext
{
    private static readonly string Wwwroot = Path.Combine(Racine(), "src", "Gprojet-Front", "wwwroot");

    private static string Racine()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory);
        while (d is not null && !File.Exists(Path.Combine(d.FullName, "CLAUDE.md")))
        {
            d = d.Parent;
        }

        return d?.FullName ?? throw new InvalidOperationException("Racine du dépôt introuvable.");
    }

    private static string Lire(string chemin) => File.ReadAllText(Path.Combine(Wwwroot, chemin));

    [Fact]
    public void Le_manifeste_contient_les_champs_requis_et_des_icones_existantes()
    {
        using var doc = JsonDocument.Parse(Lire("manifest.webmanifest"));
        var m = doc.RootElement;
        foreach (var champ in new[] { "id", "name", "short_name", "start_url", "scope", "display", "theme_color", "background_color", "icons" })
        {
            m.TryGetProperty(champ, out var v).Should().BeTrue(champ);
            v.ValueKind.Should().NotBe(JsonValueKind.Null, champ);
        }

        m.GetProperty("display").GetString().Should().BeOneOf("standalone", "fullscreen", "minimal-ui");
        m.GetProperty("start_url").GetString().Should().StartWith(m.GetProperty("scope").GetString());
        m.GetProperty("id").GetString().Should().StartWith(m.GetProperty("scope").GetString());
        m.GetProperty("theme_color").GetString().Should().MatchRegex("^#[0-9a-fA-F]{6}$");
        m.GetProperty("background_color").GetString().Should().MatchRegex("^#[0-9a-fA-F]{6}$");

        var icones = m.GetProperty("icons").EnumerateArray().ToList();
        icones.Select(i => i.GetProperty("sizes").GetString()).Should().Contain(["192x192", "512x512"]);
        foreach (var i in icones)
        {
            File.Exists(Path.Combine(Wwwroot, i.GetProperty("src").GetString()!)).Should().BeTrue(i.GetProperty("src").GetString());
            i.GetProperty("type").GetString().Should().Be("image/png");
        }
    }

    [Fact]
    public void Index_declare_le_manifeste_et_charge_le_script_pwa_sans_ressource_externe()
    {
        var html = Lire("index.html");
        html.Should().Contain("rel=\"manifest\" href=\"manifest.webmanifest\"").And.Contain("js/pwa.js").And.Contain("theme-color");
        Lire("js/pwa.js").Should().Contain("serviceWorker.register('service-worker.js')");
        HttpExterne().IsMatch(html + Lire("js/pwa.js") + Lire("service-worker.published.js") + Lire("manifest.webmanifest")).Should().BeFalse();
    }

    [GeneratedRegex("https?://(?!localhost)", RegexOptions.IgnoreCase)]
    private static partial Regex HttpExterne();

    [Fact]
    public void Le_service_worker_est_declare_dans_le_projet_avec_une_version_de_developpement_passive()
    {
        var csproj = File.ReadAllText(Path.Combine(Racine(), "src", "Gprojet-Front", "Gprojet-Front.csproj"));
        csproj.Should().Contain("<ServiceWorkerAssetsManifest>service-worker-assets.js</ServiceWorkerAssetsManifest>");
        csproj.Should().Contain("<ServiceWorker Include=\"wwwroot\\service-worker.js\" PublishedContent=\"wwwroot\\service-worker.published.js\"");
        Lire("service-worker.js").Should().NotContain("caches.");
    }

    [Fact]
    public void Le_service_worker_publie_met_en_cache_le_statique_versionne_et_purge_les_anciennes_versions()
    {
        var sw = Lire("service-worker.published.js");
        sw.Should().Contain("self.assetsManifest.assets").And.Contain("self.assetsManifest.version")
            .And.Contain("caches.delete").And.Contain("n !== NOM_CACHE").And.Contain("index.html");
        sw.Should().Contain(@"/\.wasm$/").And.Contain(@"/\.css$/").And.Contain(@"/\.dll$/");
    }

    [Fact]
    public void Le_service_worker_ne_touche_ni_aux_ecritures_ni_a_l_api_ni_a_l_authentification()
    {
        var sw = Lire("service-worker.published.js");
        sw.Should().Contain("requete.method !== 'GET'").And.Contain("url.origin !== self.location.origin");
        var chemins = Regex.Match(sw, @"CHEMINS_DYNAMIQUES = /\^\\/\((?<liste>[^)]+)\)").Groups["liste"].Value.Split('|');
        chemins.Should().Contain(["api", "bff", "hubs", "health"]);
        // Aucune écriture dans le cache en dehors de l'installation : une réponse du réseau n'est jamais stockée.
        sw.Should().NotContain("cache.put").And.NotContain(".put(");
        Regex.Count(sw, "addAll").Should().Be(1);
        sw.Should().NotContain("localStorage").And.NotContain("Authorization");
    }

    // --- Invitation d'installation ---

    private PwaService Preparer(string? refus = null)
    {
        Services.AddLocalization();
        System.Globalization.CultureInfo.CurrentUICulture = System.Globalization.CultureInfo.GetCultureInfo("fr-MA");
        JSInterop.Mode = JSRuntimeMode.Loose;
        JSInterop.Setup<string?>("gpStockage.lire", PwaService.CleRefus).SetResult(refus);
        var pwa = new PwaService(JSInterop.JSRuntime);
        Services.AddSingleton(pwa);
        return pwa;
    }

    [Fact]
    public async Task L_invitation_n_apparait_que_si_le_navigateur_la_propose_et_se_ferme_avec_memorisation()
    {
        var pwa = Preparer();
        var cut = Render<InvitationInstallation>();
        cut.FindAll("#invitation-installation").Should().BeEmpty();

        await cut.InvokeAsync(() => pwa.SurEtat(true, true));
        var region = cut.Find("#invitation-installation");
        region.GetAttribute("role").Should().Be("region");
        region.GetAttribute("aria-label").Should().NotBeNullOrWhiteSpace();
        cut.Markup.Should().Contain("Installer l'application");

        cut.Find("#invitation-installation button.topbar-btn").Click();
        cut.FindAll("#invitation-installation").Should().BeEmpty();
        JSInterop.VerifyInvoke("gpStockage.ecrire").Arguments.Should().Equal(PwaService.CleRefus, "1");
    }

    [Fact]
    public async Task Un_refus_deja_memorise_masque_l_invitation()
    {
        var pwa = Preparer("1");
        var cut = Render<InvitationInstallation>();
        await cut.InvokeAsync(() => pwa.SurEtat(true, true));
        cut.FindAll("#invitation-installation").Should().BeEmpty();
    }

    [Fact]
    public async Task Hors_ligne_un_bandeau_annonce_que_les_donnees_sont_indisponibles()
    {
        var pwa = Preparer();
        var cut = Render<InvitationInstallation>();
        cut.FindAll("#bandeau-hors-ligne").Should().BeEmpty();
        await cut.InvokeAsync(() => pwa.SurEtat(false, false));
        cut.Find("#bandeau-hors-ligne").GetAttribute("role").Should().Be("status");
    }

    [Fact]
    public async Task Installer_declenche_l_invitation_du_navigateur()
    {
        var pwa = Preparer();
        var cut = Render<InvitationInstallation>();
        await cut.InvokeAsync(() => pwa.SurEtat(true, true));
        cut.Find("#invitation-installation button.toolbar-btn").Click();
        JSInterop.VerifyInvoke("gpPwa.installer");
    }
}
