using FluentAssertions;
using Microsoft.Playwright;

namespace Gprojet.E2E.Tests;

/// <summary>
/// Arabe (ar-MA, RTL) : dir/lang corrects et aucun débordement horizontal aux largeurs 1280, 768 et 375 ; une capture par page
/// et par largeur est écrite dans TestResults/captures-ar (hors dépôt, ignoré par Git). Chromium requis (voir <see cref="HoteE2E"/>).
/// </summary>
[Trait("Category", "E2E")]
[Collection(HoteE2E.Collection)]
public sealed class ArabeRtlTests(HoteE2E hote)
{
    public static TheoryData<string> Pages() => new()
    {
        "/", "/projets", "/projets/{p}", "/projets/{p}/planification", "/projets/{p}/planification|kanban", "/projets/{p}/planification|gantt",
        "/projets/{p}/planification|pert", "/projets/{p}/modelisation", "/projets/{p}/generation", "/taches", "/temps", "/organisation",
        "/organisation/agents", "/vues", "/ma-journee", "/accessibilite", "/portefeuille",
    };

    // Éléments visibles dont le rectangle sort de la fenêtre, hors contenus dans un conteneur à défilement (overflow-x auto/scroll ; « hidden » n'excuse pas : un contenu rogné est inaccessible)
    // ou hors flux (fixed, éléments masqués).
    private const string Script = """
        () => {
            const vw = document.documentElement.clientWidth;
            const defile = e => { for (let p = e.parentElement; p && p !== document.body; p = p.parentElement) {
                const o = getComputedStyle(p).overflowX; if (o === 'auto' || o === 'scroll') return true; } return false; };
            const hors = [];
            for (const e of document.body.querySelectorAll('*')) {
                const s = getComputedStyle(e);
                if (s.visibility === 'hidden' || s.display === 'none' || s.position === 'fixed') continue;
                const r = e.getBoundingClientRect();
                if (r.width === 0 || r.height === 0) continue;
                if ((r.left < -1 || r.right > vw + 1) && !defile(e) && !e.closest('.sr-only, .skip-link'))
                    hors.push(e.tagName.toLowerCase() + '.' + (e.className || '').toString().split(' ')[0] + ' [' + Math.round(r.left) + ',' + Math.round(r.right) + ']');
            }
            return { scrollWidth: document.documentElement.scrollWidth, clientWidth: vw, dir: document.documentElement.dir,
                     lang: document.documentElement.lang, pageDir: document.querySelector('.page')?.getAttribute('dir'), hors: hors.slice(0, 15) };
        }
        """;

    [Theory]
    [MemberData(nameof(Pages))]
    public async Task Page_arabe_rtl_sans_debordement_horizontal(string modele)
    {
        // "route|onglet" : après chargement, clic sur l'onglet pl-onglet-<onglet> (vues Kanban, Gantt, PERT).
        var onglet = modele.Contains('|') ? modele[(modele.IndexOf('|') + 1)..] : null;
        modele = modele.Split('|')[0] + (onglet is null ? "" : "#" + onglet);
        var chemin = modele.Split('#')[0].Replace("{p}", hote.ProjetId.ToString());
        var dossier = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "TestResults", "captures-ar");
        Directory.CreateDirectory(dossier);
        await using var ctx = await hote.ContexteConnecteAsync("A0001", "ar-MA");
        var page = await ctx.NewPageAsync();
        var fautes = new List<string>();

        foreach (var largeur in new[] { 1280, 768, 375 })
        {
            await page.SetViewportSizeAsync(largeur, 900);
            await page.GotoAsync(chemin);
            await page.WaitForSelectorAsync(".chargement-initial", new() { State = WaitForSelectorState.Detached, Timeout = 60000 });
            await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
            await page.WaitForTimeoutAsync(800);
            page.Url.Should().NotContain("/connexion");
            (await page.Locator("main#contenu").InnerTextAsync()).Trim().Should().NotBeEmpty();

            if (onglet is not null)
            {
                await page.ClickAsync("#pl-onglet-" + onglet);
                await page.WaitForTimeoutAsync(1200);
            }

            var nom = (modele == "/" ? "accueil" : modele.Trim('/').Replace("{p}", "projet").Replace('/', '_').Replace('#', '_')) + $"-{largeur}.png";
            await page.ScreenshotAsync(new() { Path = Path.Combine(dossier, nom), FullPage = true });

            var m = await page.EvaluateAsync<System.Text.Json.JsonElement>(Script);
            m.GetProperty("dir").GetString().Should().Be("rtl");
            m.GetProperty("lang").GetString().Should().StartWith("ar");
            m.GetProperty("pageDir").GetString().Should().Be("rtl");
            var sw = m.GetProperty("scrollWidth").GetInt32();
            var cw = m.GetProperty("clientWidth").GetInt32();
            var hors = string.Join(", ", m.GetProperty("hors").EnumerateArray().Select(x => x.GetString()));
            if (sw > cw || hors.Length > 0)
            {
                fautes.Add($"{largeur}px : scrollWidth {sw} > clientWidth {cw} ; hors fenêtre : {hors}");
            }
        }

        fautes.Should().BeEmpty($"{chemin} ne doit pas déborder horizontalement en arabe");
    }
}
