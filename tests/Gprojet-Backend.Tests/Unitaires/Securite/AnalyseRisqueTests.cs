using FluentAssertions;
using Gprojet.Backend.Entities.Securite;
using Gprojet.Backend.Services.Securite;

namespace Gprojet.Backend.Tests.Unitaires.Securite;

/// <summary>Analyse de risques simplifiée et modèles de checklist (P15-T05).</summary>
public sealed class AnalyseRisqueTests
{
    [Theory]
    [InlineData(1, 1, 1, NiveauRisque.Faible)]
    [InlineData(2, 2, 4, NiveauRisque.Faible)]
    [InlineData(2, 3, 6, NiveauRisque.Moyen)]
    [InlineData(3, 3, 9, NiveauRisque.Moyen)]
    [InlineData(3, 4, 12, NiveauRisque.Eleve)]
    [InlineData(4, 4, 16, NiveauRisque.Eleve)]
    [InlineData(4, 5, 20, NiveauRisque.Critique)]
    [InlineData(5, 5, 25, NiveauRisque.Critique)]
    public void Score_et_niveau_suivent_probabilite_fois_impact(short p, short i, int score, NiveauRisque niveau)
    {
        AnalyseRisque.Score(p, i).Should().Be(score);
        AnalyseRisque.Niveau(p, i).Should().Be(niveau);
    }

    [Fact]
    public void Sans_probabilite_ou_impact_pas_de_score()
    {
        AnalyseRisque.Score(null, 3).Should().BeNull();
        AnalyseRisque.Niveau(3, null).Should().BeNull();
    }

    [Fact]
    public void Les_modeles_ont_leurs_points_aux_codes_uniques()
    {
        CatalogueChecklists.Points(ReferentielSecurite.OwaspTop10).Should().HaveCount(10);
        CatalogueChecklists.Points(ReferentielSecurite.Asvs).Should().HaveCount(14);
        foreach (var r in new[] { ReferentielSecurite.OwaspTop10, ReferentielSecurite.Asvs })
        {
            CatalogueChecklists.Points(r).Select(p => p.Code).Should().OnlyHaveUniqueItems();
        }
    }
}
