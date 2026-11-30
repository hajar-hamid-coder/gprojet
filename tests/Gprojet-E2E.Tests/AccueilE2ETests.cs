using FluentAssertions;
using Microsoft.Playwright;

namespace Gprojet.E2E.Tests;

/// <summary>Parcours d'accueil : contexte vierge, il s'ouvre une fois, passe l'audit axe, se ferme par Échap et ne revient pas au rechargement.</summary>
[Trait("Category", "E2E")]
[Collection(HoteE2E.Collection)]
public sealed class AccueilE2ETests(HoteE2E hote)
{
    [Fact]
    public async Task Le_parcours_s_ouvre_une_fois_sans_violation_puis_ne_reapparait_pas()
    {
        await using var ctx = await hote.ContexteConnecteAsync("A0001", "fr-FR", accueilDejaVu: false);
        var page = await ctx.NewPageAsync();
        await page.GotoAsync("/");
        await page.WaitForSelectorAsync(".chargement-initial", new() { State = WaitForSelectorState.Detached, Timeout = 60000 });

        var dialogue = page.Locator(".dialogue[role=dialog]");
        await dialogue.WaitForAsync(new() { Timeout = 15000 });
        await page.WaitForTimeoutAsync(800); // fin des apparitions (.animate-in, dialogue) : contrastes mesurés à opacité pleine
        (await AccessibiliteTests.ExecuterAxeAsync(page)).Should().BeEmpty("le parcours d'accueil doit être sans violation serious/critical");

        await page.Keyboard.PressAsync("Escape");
        await dialogue.WaitForAsync(new() { State = WaitForSelectorState.Detached });
        // Mémorisation écrite avant de recharger (le stockage est asynchrone côté JS).
        await page.WaitForFunctionAsync("() => Object.keys(localStorage).some(k => k.startsWith('gp.accueil.'))");

        await page.ReloadAsync();
        await page.WaitForSelectorAsync(".chargement-initial", new() { State = WaitForSelectorState.Detached, Timeout = 60000 });
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        await page.WaitForTimeoutAsync(800);
        (await page.Locator(".dialogue[role=dialog]").CountAsync()).Should().Be(0, "le parcours ne s'affiche qu'une fois");
    }
}
