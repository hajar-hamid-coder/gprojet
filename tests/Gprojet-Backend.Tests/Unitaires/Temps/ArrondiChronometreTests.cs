using FluentAssertions;
using Gprojet.Backend.Services.Temps;

namespace Gprojet.Backend.Tests.Unitaires.Temps;

[Trait("Category", "Temps")]
public class ArrondiChronometreTests
{
    [Theory]
    [InlineData(0, 0.25)]
    [InlineData(1, 0.25)]
    [InlineData(15, 0.25)]
    [InlineData(16, 0.5)]
    [InlineData(60, 1.0)]
    [InlineData(68, 1.25)]
    [InlineData(61, 1.25)]
    [InlineData(-5, 0.25)]
    public void Quart_d_heure_superieur_minimum_un_quart(int minutes, double attendu) =>
        ArrondiChronometre.EnHeures(TimeSpan.FromMinutes(minutes)).Should().Be((decimal)attendu);

    [Fact]
    public void Une_seconde_au_dela_du_quart_passe_au_quart_suivant() =>
        ArrondiChronometre.EnHeures(TimeSpan.FromMinutes(15) + TimeSpan.FromSeconds(1)).Should().Be(0.5m);
}
