using System.Text.Json;
using FluentAssertions;
using Microsoft.Playwright;

namespace Gprojet.E2E.Tests;

/// <summary>
/// Audit axe-core (WCAG 2.2 AA / RGAA) des pages principales : 0 violation « serious » ou « critical ».
/// Aucune règle désactivée. Chromium requis (voir <see cref="HoteE2E"/>).
/// </summary>
[Trait("Category", "E2E")]
[Collection(HoteE2E.Collection)]
public sealed class AccessibiliteTests(HoteE2E hote)
{
    private static readonly string[] Etiquettes = ["wcag2a", "wcag2aa", "wcag21a", "wcag21aa", "wcag22aa"];
    private static readonly string Axe = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "axe", "axe.min.js"));

    // Directeur (A0001) : voit tout le périmètre ; les 15 pages principales du menu et d'un projet.
    public static TheoryData<string> Pages() => new()
    {
        "/", "/projets", "/projets/{p}", "/projets/{p}/planification", "/taches", "/temps", "/mon/tableau",
        "/portefeuille", "/organisation", "/organisation/agents", "/projets/{p}/modelisation",
        "/projets/{p}/generation", "/projets/{p}/recette", "/vues", "/ma-journee",
    };

    [Theory]
    [MemberData(nameof(Pages))]
    public async Task Page_sans_violation_serious_ou_critical(string modele)
    {
        var violations = await AuditerAsync("A0001", "fr-FR", modele.Replace("{p}", hote.ProjetId.ToString()));
        violations.Should().BeEmpty("la page {0} doit être sans violation serious/critical", modele);
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/ma-journee")]
    public async Task Pages_en_arabe_rtl_sans_violation(string chemin)
    {
        var violations = await AuditerAsync("A0001", "ar-MA", chemin);
        violations.Should().BeEmpty();
    }

    [Fact]
    public async Task Declaration_accessibilite_sans_violation()
    {
        var violations = await AuditerAsync("A0001", "fr-FR", "/accessibilite");
        violations.Should().BeEmpty();
    }

    [Fact]
    public async Task Connexion_sans_violation()
    {
        var ctx = await hote.Navigateur.NewContextAsync(new() { BaseURL = hote.Url, Locale = "fr-FR" });
        var page = await ctx.NewPageAsync();
        await page.GotoAsync("/connexion");
        await page.WaitForSelectorAsync("#matricule");
        (await ExecuterAxeAsync(page)).Should().BeEmpty();
        await ctx.CloseAsync();
    }

    private async Task<List<string>> AuditerAsync(string matricule, string locale, string chemin)
    {
        await using var ctx = await hote.ContexteConnecteAsync(matricule, locale);
        var page = await ctx.NewPageAsync();
        await page.GotoAsync(chemin);
        // Blazor WASM : le gabarit statique « chargement-initial » disparaît quand l'application est montée.
        await page.WaitForSelectorAsync(".chargement-initial", new() { State = WaitForSelectorState.Detached, Timeout = 60000 });
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        await page.WaitForTimeoutAsync(800); // fin des apparitions (.animate-in 0.25 s) : contrastes mesurés à opacité pleine
        // Garde-fou : la page auditée est bien l'écran demandé (ni connexion, ni écran vide).
        page.Url.Should().NotContain("/connexion");
        (await page.Locator("main#contenu").InnerTextAsync()).Trim().Should().NotBeEmpty($"{chemin} doit afficher du contenu");
        return await ExecuterAxeAsync(page);
    }

    internal static async Task<List<string>> ExecuterAxeAsync(IPage page)
    {
        await page.EvaluateAsync(Axe);
        var json = await page.EvaluateAsync<JsonElement>(
            "tags => axe.run(document, { runOnly: { type: 'tag', values: tags } }).then(r => r.violations.map(v => ({ id: v.id, impact: v.impact, nodes: v.nodes.map(n => n.target.join(' ') + ' :: ' + ((n.any[0] || n.all[0] || n.none[0] || {}).message || '').slice(0, 130)) })))",
            Etiquettes);
        return json.EnumerateArray()
            .Where(v => v.GetProperty("impact").GetString() is "serious" or "critical")
            .Select(v => $"{v.GetProperty("id").GetString()} [{v.GetProperty("impact").GetString()}] : "
                + string.Join(" | ", v.GetProperty("nodes").EnumerateArray().Take(12).Select(n => n.GetString())))
            .ToList();
    }
}
