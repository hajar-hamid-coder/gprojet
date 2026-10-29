using FluentAssertions;
using Gprojet.Backend.Services.Planification;
using Gprojet.Backend.Services.Temps;

namespace Gprojet.Backend.Tests.Unitaires.Temps;

/// <summary>
/// Synthèse de charge et reprévision (P7-T05, H-120). 8 h par jour. Formule de reprévision (voir <see cref="Reprevision"/>) :
/// écoulés = jours ouvrés dans [début, aujourd'hui) ; réalisé = estimé − reste ; vélocité = réalisé / écoulés ;
/// restants = ⌈reste / vélocité⌉ jours ouvrés ; fin = restants-ième jour ouvré à partir d'aujourd'hui (compris s'il est ouvré).
/// </summary>
[Trait("Category", "Temps")]
public class CalculChargeTests
{
    private static readonly int[] LundiVendredi = [1, 2, 3, 4, 5];

    private static LigneSynthese Ligne(decimal estimeH, decimal consommeH, decimal seuil = 80m) =>
        CalculCharge.Ligne(Guid.NewGuid(), null, "x", estimeH, consommeH, 0m, 8m, seuil);

    [Fact]
    public void Estime_10_jours_consomme_8_5_jours_donne_85_pour_cent_et_une_alerte_au_seuil_80()
    {
        var l = Ligne(80m, 68m);

        l.EstimeJ.Should().Be(10m);
        l.ConsommeJ.Should().Be(8.5m);
        l.EcartJ.Should().Be(-1.5m);
        l.PctConsomme.Should().Be(85m);
        l.EnAlerte.Should().BeTrue();
    }

    [Fact]
    public void Consomme_7_5_jours_sur_10_donne_75_pour_cent_sans_alerte()
    {
        var l = Ligne(80m, 60m);

        l.ConsommeJ.Should().Be(7.5m);
        l.PctConsomme.Should().Be(75m);
        l.EnAlerte.Should().BeFalse();
    }

    [Fact]
    public void Le_seuil_est_atteint_a_l_egalite_et_depasse_donne_un_ecart_positif()
    {
        Ligne(80m, 64m).EnAlerte.Should().BeTrue("64 h sur 80 h = 80 % pile");
        Ligne(80m, 63.99m).EnAlerte.Should().BeFalse();
        Ligne(80m, 100m).EcartJ.Should().Be(2.5m);
        Ligne(80m, 100m, seuil: 120m).EnAlerte.Should().BeTrue("125 % >= 120 %");
        Ligne(80m, 68m, seuil: 90m).EnAlerte.Should().BeFalse();
    }

    [Fact]
    public void Sans_estimation_pas_de_pourcentage_ni_d_alerte_ni_de_division_par_zero()
    {
        var l = Ligne(0m, 12m);

        l.PctConsomme.Should().BeNull();
        l.EnAlerte.Should().BeFalse();
        l.EcartJ.Should().Be(1.5m);
    }

    // Débuté le lundi 5 octobre 2026, nous sommes le lundi 19 : 10 jours ouvrés écoulés. Estimé 20 j-h, reste 12 j-h.
    // Réalisé 8 j-h => vélocité 0,8 j-h par jour ouvré => 12 / 0,8 = 15 jours ouvrés restants.
    // 15e jour ouvré à partir du lundi 19 inclus : 19-23 oct (5), 26-30 oct (10), 2-6 nov (15) => vendredi 6 novembre 2026.
    private static CalendrierOuvre Calendrier(params DateOnly[] feries) => new(new DateOnly(2026, 10, 5), LundiVendredi, new HashSet<DateOnly>(feries));

    [Fact]
    public void Reprevision_calculee_a_la_main_estime_20_reste_12_apres_10_jours_donne_le_6_novembre()
    {
        Reprevision.JoursOuvresRestants(20m, 12m, 10).Should().Be(15);

        Reprevision.FinReprevue(new DateOnly(2026, 10, 5), new DateOnly(2026, 10, 19), 20m, 12m, Calendrier())
            .Should().Be(new DateOnly(2026, 11, 6));
    }

    [Fact]
    public void Un_jour_ferie_dans_l_intervalle_decale_la_fin_reprevue()
    {
        // Mercredi 21 octobre férié : le 15e jour ouvré devient le lundi 9 novembre.
        Reprevision.FinReprevue(new DateOnly(2026, 10, 5), new DateOnly(2026, 10, 19), 20m, 12m, Calendrier(new DateOnly(2026, 10, 21)))
            .Should().Be(new DateOnly(2026, 11, 9));
    }

    [Fact]
    public void Les_jours_restants_sont_arrondis_a_l_entier_superieur()
    {
        // Réalisé 8, 11 jours écoulés, reste 12 : 12 * 11 / 8 = 16,5 => 17.
        Reprevision.JoursOuvresRestants(20m, 12m, 11).Should().Be(17);
    }

    [Fact]
    public void Aujourd_hui_non_ouvre_la_premiere_journee_restante_est_le_prochain_jour_ouvre()
    {
        // Samedi 17 octobre : 10 jours ouvrés écoulés (5-9, 12-16) ; 1 jour restant = lundi 19 (estimé 88, reste 8 => réalisé 80 ; 8 * 10 / 80 = 1).
        Reprevision.FinReprevue(new DateOnly(2026, 10, 5), new DateOnly(2026, 10, 17), 88m, 8m, Calendrier())
            .Should().Be(new DateOnly(2026, 10, 19));
    }

    [Fact]
    public void Cas_limites_sans_donnee_de_velocite_pas_de_reprevision_et_pas_d_exception()
    {
        var debut = new DateOnly(2026, 10, 5);
        var jour = new DateOnly(2026, 10, 19);

        Reprevision.FinReprevue(null, jour, 20m, 12m, Calendrier()).Should().BeNull("pas de date de début");
        Reprevision.FinReprevue(debut, debut, 20m, 12m, Calendrier()).Should().BeNull("le projet n'a pas commencé");
        Reprevision.FinReprevue(debut, debut.AddDays(-3), 20m, 12m, Calendrier()).Should().BeNull("début dans le futur");
        Reprevision.FinReprevue(debut, jour, 20m, 20m, Calendrier()).Should().BeNull("aucun avancement : vélocité nulle");
        Reprevision.FinReprevue(debut, jour, 20m, 0m, Calendrier()).Should().BeNull("plus rien à faire");
        Reprevision.FinReprevue(debut, jour, 0m, 0m, Calendrier()).Should().BeNull("aucune estimation");
        Reprevision.FinReprevue(debut, jour, 20m, 25m, Calendrier()).Should().BeNull("reste supérieur à l'estimé : avancement négatif");
        Reprevision.JoursOuvresRestants(100000m, 99999.99m, 10).Should().BeNull("vélocité quasi nulle : au-delà de la limite");
    }
}
