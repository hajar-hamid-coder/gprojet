using FluentAssertions;
using Gprojet.Backend.Common;
using Gprojet.Backend.Common.Reporting;
using Gprojet.Backend.Contracts.Projets;
using Gprojet.Backend.Entities.Projets;
using Gprojet.Backend.Mapping.Reporting;
using Gprojet.Backend.Services.Reporting;

namespace Gprojet.Backend.Tests.Unitaires.Reporting;

/// <summary>Tableau de bord de l'agent (P8-T05) : échéances, conversion en jours-homme et refus des chefs (sans base).</summary>
[Trait("Category", "Unitaires")]
public sealed class TableauDeBordAgentTests
{
    private static readonly DateOnly J = new(2095, 6, 15);
    private static readonly Guid Projet = Guid.NewGuid();

    private static MaTache Tache(string wbs, DateOnly? fin) => new(Guid.NewGuid(), Projet, "P1", wbs, "T" + wbs, Priorite.Haute, 10m, 16m, fin);

    private static MonTicket Ticket(string numero, DateOnly? echeance) => new(Guid.NewGuid(), Projet, "P1", numero, "K" + numero, Priorite.Normale, 1, false, "Ouvert", echeance);

    [Fact]
    public void Les_echeances_listent_les_retards_et_les_14_jours_a_venir_dans_l_ordre()
    {
        var t = new TableauDeBordAgent(J, 8m, new TempsSemaine(J, 0m, 40m),
            [Tache("1.1", J.AddDays(14)), Tache("1.2", J.AddDays(15)), Tache("1.3", null), Tache("1.4", J.AddDays(-3))],
            [Ticket("TCK-2", J), Ticket("TCK-1", J), Ticket("TCK-3", null)]);

        t.Echeances.Select(e => (e.Reference, e.EstTicket, e.JoursRestants)).Should().Equal(
            ("1.4", false, -3), ("TCK-1", true, 0), ("TCK-2", true, 0), ("1.1", false, 14));
    }

    [Fact]
    public void Le_mapping_convertit_les_heures_en_jours_homme()
    {
        var t = new TableauDeBordAgent(J, 8m, new TempsSemaine(J, 12m, 40m), [Tache("1.1", J.AddDays(2))], [Ticket("TCK-1", null)]);

        var dto = TableauDeBordMapper.VersDto(t);

        (dto.Temps.SaisiJ, dto.Temps.CapaciteJ).Should().Be((1.5m, 5m));
        dto.Taches.Should().ContainSingle().Which.ResteJ.Should().Be(2m);
        dto.Taches[0].Priorite.Should().Be(PrioriteProjet.Haute);
        dto.Tickets.Should().ContainSingle().Which.Priorite.Should().Be(PrioriteProjet.Normale);
        dto.Echeances.Should().ContainSingle().Which.JoursRestants.Should().Be(2);
    }

    [Fact]
    public async Task Un_chef_est_refuse()
    {
        var service = new ReportingService(null!, null!, null!);

        foreach (var role in new[] { RoleHierarchique.ChefService, RoleHierarchique.ChefDivision, RoleHierarchique.Directeur })
        {
            var act = () => service.TableauDeBordAgentAsync(new Perimetre(Guid.NewGuid(), role, ["a"], J));

            await act.Should().ThrowAsync<AccesRefuseException>();
        }
    }
}
