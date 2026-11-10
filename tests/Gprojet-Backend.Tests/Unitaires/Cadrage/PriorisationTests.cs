using FluentAssertions;
using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Cadrage;
using Gprojet.Backend.Services.Cadrage;

namespace Gprojet.Backend.Tests.Unitaires.Cadrage;

public sealed class PriorisationTests
{
    private static Idee Idee(int numero, int? reach = null, decimal? impact = null, decimal? confiance = null, short? valeur = null, short? effort = null) =>
        new() { Numero = numero, Titre = "I" + numero, Reach = reach, Impact = impact, Confiance = confiance, Valeur = valeur, Effort = effort };

    [Theory]
    [InlineData(1000, 2, 0.8, 4, 400)]
    [InlineData(500, 3, 0.5, 4, 187.5)]
    [InlineData(0, 3, 1, 1, 0)]
    [InlineData(100, 0.25, 1, 3, 8.33)]       // 8,333… arrondi à 8,33
    [InlineData(1, 1, 0.5, 8, 0.06)]          // 0,0625 arrondi à 0,06
    [InlineData(1, 1, 0.5, 3, 0.17)]          // 0,1666… arrondi à 0,17
    public void Rice_est_exact_et_arrondi_a_deux_decimales(int reach, double impact, double confiance, double effort, double attendu) =>
        Priorisation.Rice(reach, (decimal)impact, (decimal)confiance, (decimal)effort).Should().Be((decimal)attendu);

    [Fact]
    public void Le_milieu_est_arrondi_a_l_ecart_de_zero() =>
        Priorisation.ValeurEffort(1.005m, 1m).Should().Be(1.01m);

    [Theory]
    [InlineData(-1, 1, 1, 1)]
    [InlineData(1, 5, 1, 1)]
    [InlineData(1, 1, 1.5, 1)]
    [InlineData(1, 1, -0.1, 1)]
    [InlineData(1, 1, 1, 0)]
    [InlineData(1, 1, 1, -2)]
    public void Rice_refuse_les_criteres_invalides_dont_l_effort_nul(int reach, double impact, double confiance, double effort)
    {
        var act = () => Priorisation.Rice(reach, (decimal)impact, (decimal)confiance, (decimal)effort);
        act.Should().Throw<RequeteInvalideException>();
    }

    [Fact]
    public void Valeur_effort_divise_et_refuse_l_effort_nul()
    {
        Priorisation.ValeurEffort(5, 2).Should().Be(2.5m);
        Priorisation.ValeurEffort(4, 3).Should().Be(1.33m);
        ((Action)(() => Priorisation.ValeurEffort(5, 0))).Should().Throw<RequeteInvalideException>();
    }

    [Fact]
    public void Classement_trie_par_score_decroissant_ex_aequo_par_numero_et_non_evalues_en_fin()
    {
        var idees = new[]
        {
            Idee(5, 100, 1, 1, effort: 2),     // 50
            Idee(2, 200, 1, 1, effort: 4),     // 50 : ex æquo avec IDE-5, numéro plus petit d'abord
            Idee(3),                            // non évalué
            Idee(4, 1000, 2, 0.8m, effort: 4), // 400
            Idee(1, 10, 1, 1),                 // effort manquant : non évalué
        };
        var c = Priorisation.Classer(idees, MethodeClassement.Rice);
        c.Select(x => (x.Idee.Numero, x.Rang, x.Score)).Should().Equal((4, (int?)1, (decimal?)400m), (2, 2, 50m), (5, 3, 50m), (1, null, null), (3, null, null));
        Priorisation.Classer(idees.Reverse(), MethodeClassement.Rice).Select(x => x.Idee.Numero).Should().Equal(c.Select(x => x.Idee.Numero), "déterministe quel que soit l'ordre d'entrée");
    }

    [Fact]
    public void Classement_valeur_effort_et_methode_inconnue()
    {
        var c = Priorisation.Classer([Idee(1, valeur: 3, effort: 3), Idee(2, valeur: 5, effort: 2)], MethodeClassement.ValeurEffort);
        c.Select(x => (x.Idee.Numero, x.Score)).Should().Equal((2, (decimal?)2.5m), (1, 1m));
        ((Action)(() => Priorisation.Classer([Idee(1)], (MethodeClassement)99))).Should().Throw<RequeteInvalideException>();
    }
}
