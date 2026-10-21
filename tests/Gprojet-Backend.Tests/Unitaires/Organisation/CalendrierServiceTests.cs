using FluentAssertions;
using Gprojet.Backend.Entities.Organisation;
using Gprojet.Backend.Services.Organisation;

namespace Gprojet.Backend.Tests.Unitaires.Organisation;

public sealed class CalendrierServiceTests
{
    private static readonly int[] LundiVendredi = [1, 2, 3, 4, 5];
    private static readonly DateOnly Lundi = new(2026, 10, 19);

    private static DateOnly Jour(int decalage) => Lundi.AddDays(decalage);

    private static Absence Absence(int debut, int fin, bool demi = false) => new() { DateDebut = Jour(debut), DateFin = Jour(fin), DemiJournee = demi };

    private static decimal Calculer(int debut, int fin, int[] feries, params Absence[] absences) =>
        CalendrierService.Calculer(Jour(debut), Jour(fin), LundiVendredi, feries.Select(Jour).ToHashSet(), absences);

    private static decimal Calculer(int debut, int fin) => Calculer(debut, fin, []);

    [Fact]
    public void Une_semaine_complete_vaut_cinq_jours_et_le_week_end_zero()
    {
        Calculer(0, 6).Should().Be(5);
        Calculer(5, 6).Should().Be(0);
    }

    [Fact]
    public void Une_demi_journee_vaut_un_demi()
    {
        Calculer(0, 4, [], Absence(3, 3, demi: true)).Should().Be(4.5m);
    }

    [Fact]
    public void Un_ferie_et_une_demi_journee_se_cumulent()
    {
        Calculer(0, 4, [2], Absence(3, 3, demi: true)).Should().Be(3.5m);
    }

    [Fact]
    public void Une_absence_a_cheval_sur_un_week_end_n_est_pas_comptee_deux_fois()
    {
        // Vendredi 23 au lundi 26 : seuls vendredi et lundi sont des jours ouvrés absents.
        Calculer(0, 7, [], Absence(4, 7)).Should().Be(4);
    }

    [Fact]
    public void Un_ferie_un_week_end_est_sans_effet()
    {
        Calculer(0, 6, [5]).Should().Be(5);
    }

    [Fact]
    public void Une_absence_qui_recoupe_un_ferie_ne_retire_que_les_autres_jours()
    {
        Calculer(0, 4, [2], Absence(1, 3)).Should().Be(2);
    }

    [Fact]
    public void Une_demi_journee_sur_un_ferie_vaut_zero_et_les_bornes_sont_incluses()
    {
        Calculer(2, 2, [2], Absence(2, 2, demi: true)).Should().Be(0);
        Calculer(2, 2).Should().Be(1);
    }

    [Fact]
    public void La_semaine_ouvree_est_configurable()
    {
        CalendrierService.Calculer(Jour(0), Jour(6), [1, 2, 3, 4, 5, 6], new HashSet<DateOnly>(), []).Should().Be(6);
    }
}
