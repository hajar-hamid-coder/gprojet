using FluentAssertions;
using Gprojet.Backend.Repositories.Planification;
using Gprojet.Backend.Services.Planification;

namespace Gprojet.Backend.Tests.Unitaires.Planification;

/// <summary>Formules de remontée d'avancement et de charge (P6-T08, H-103), sans base.</summary>
public sealed class CalculAvancementTests
{
    private static TicketAvancement T(decimal? estimation, decimal? reste, bool termine) => new(Guid.Empty, estimation, reste, termine);

    [Fact]
    public void Tache_sans_ticket_garde_sa_charge_propre_et_vaut_0_ou_100_selon_le_statut()
    {
        CalculAvancement.Tache(8m, false, []).Should().Be(new CumulAvancement(8m, 8m, 0m));
        CalculAvancement.Tache(8m, true, []).Should().Be(new CumulAvancement(8m, 0m, 100m));
    }

    [Fact]
    public void Tache_avec_tickets_ponderes_par_estimation()
    {
        // charge 10, reste 4 (le ticket terminé compte pour 0, même avec un reste saisi) : 60 %.
        CalculAvancement.Tache(99m, false, [T(6, 6, true), T(4, 4, false)]).Should().Be(new CumulAvancement(10m, 4m, 60m));
        // reste absent = estimation ; reste supérieur à l'estimation : avancement borné à 0.
        CalculAvancement.Tache(0m, false, [T(3, null, false), T(3, 9, false)]).Should().Be(new CumulAvancement(6m, 12m, 0m));
    }

    [Fact]
    public void Tache_terminee_avec_tickets_ouverts_vaut_100()
    {
        CalculAvancement.Tache(0m, true, [T(5, 5, false)]).Should().Be(new CumulAvancement(5m, 0m, 100m));
    }

    [Fact]
    public void Tickets_sans_estimation_donnent_la_part_de_tickets_termines_sur_la_charge_propre()
    {
        CalculAvancement.Tache(10m, false, [T(null, null, true), T(null, null, false), T(null, null, false)])
            .Should().Be(new CumulAvancement(10m, 6.67m, 33.33m));
    }

    [Fact]
    public void Phase_ponderee_par_la_charge_moyenne_simple_si_charges_nulles_et_phase_vide()
    {
        CalculAvancement.Agreger([new(10m, 4m, 60m), new(10m, 10m, 0m)]).Should().Be(new CumulAvancement(20m, 14m, 30m));
        CalculAvancement.Agreger([new(30m, 0m, 100m), new(10m, 10m, 0m)]).Should().Be(new CumulAvancement(40m, 10m, 75m));
        CalculAvancement.Agreger([new(0m, 0m, 100m), new(0m, 0m, 50m)]).Should().Be(new CumulAvancement(0m, 0m, 75m));
        CalculAvancement.Agreger([]).Should().Be(new CumulAvancement(0m, 0m, 0m));
    }

    [Fact]
    public void Arrondi_a_deux_decimales()
    {
        CalculAvancement.Agreger([new(3m, 2m, 100m), new(6m, 6m, 0m)]).Pct.Should().Be(33.33m);
        CalculAvancement.Tache(0m, false, [T(3, 1, false)]).Pct.Should().Be(66.67m);
    }
}
