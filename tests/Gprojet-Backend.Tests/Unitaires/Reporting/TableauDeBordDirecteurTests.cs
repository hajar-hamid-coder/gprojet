using FluentAssertions;
using Gprojet.Backend.Common;
using Gprojet.Backend.Common.Reporting;
using Gprojet.Backend.Contracts.Projets;
using Gprojet.Backend.Entities.Organisation;
using Gprojet.Backend.Entities.Projets;
using Gprojet.Backend.Mapping.Reporting;
using Gprojet.Backend.Services.Reporting;

namespace Gprojet.Backend.Tests.Unitaires.Reporting;

/// <summary>Tableau de bord du Directeur (P8-T02) : conversion en jours-homme, jours de retard et refus hors rôle (sans base).</summary>
[Trait("Category", "Unitaires")]
public sealed class TableauDeBordDirecteurTests
{
    private static readonly DateOnly J = new(2095, 6, 15);

    [Fact]
    public void Le_mapping_convertit_les_heures_en_jours_homme_et_calcule_les_retards()
    {
        var id = Guid.NewGuid();
        var projet = new ProjetReporting(id, "P1", "Projet 1", "TA", StatutProjet.EnCours, Priorite.Haute, Meteo.Rouge, "a", 40m, J.AddDays(-10), null, 60m, 50m, 30m, 1);
        var t = new TableauDeBordDirecteur(
            J, 8m,
            new SynthesePortefeuille(3, new Dictionary<StatutProjet, int> { [StatutProjet.EnCours] = 2, [StatutProjet.Brouillon] = 1 }, new Dictionary<string, int>(), new Dictionary<Priorite, int>(), new Dictionary<Meteo, int> { [Meteo.Rouge] = 3 }),
            [new ComparatifEntite(id, "Division 1", NiveauEntite.Division, 2, 1, 33.5m, 80m, 40m, 20m)],
            [new AffectationEnAttente(Guid.NewGuid(), id, "P1", "Projet 1", Guid.NewGuid(), "Division 1", DateTimeOffset.UnixEpoch, 6)],
            [projet],
            [],
            [],
            []);

        var dto = TableauDeBordMapper.VersDto(t);

        dto.NbProjets.Should().Be(3);
        dto.ParStatut.Should().Equal(new Dictionary<StatutDeProjet, int> { [StatutDeProjet.EnCours] = 2, [StatutDeProjet.Brouillon] = 1 });
        dto.ParMeteo.Should().Equal(new Dictionary<MeteoProjet, int> { [MeteoProjet.Rouge] = 3 });
        var division = dto.Divisions.Should().ContainSingle().Subject;
        (division.EstimeJ, division.ConsommeJ, division.ResteJ, division.EcartJ).Should().Be((10m, 5m, 2.5m, -5m));
        dto.NonAffectes.Should().ContainSingle().Which.JoursDAttente.Should().Be(6);
        var retard = dto.Retards.Should().ContainSingle().Subject;
        (retard.JoursDeRetard, retard.TachesEnRetard, retard.EnDepassement).Should().Be((10, 1, false));
    }

    [Fact]
    public async Task Un_chef_de_division_est_refuse()
    {
        var service = new ReportingService(null!, null!, null!);

        var act = () => service.TableauDeBordDirecteurAsync(new Perimetre(Guid.NewGuid(), RoleHierarchique.ChefDivision, ["a"], J));

        await act.Should().ThrowAsync<AccesRefuseException>();
    }

    [Fact]
    public async Task Le_tableau_de_division_est_reserve_au_chef_de_division()
    {
        var service = new ReportingService(null!, null!, null!);

        foreach (var role in new[] { RoleHierarchique.Directeur, RoleHierarchique.ChefService, RoleHierarchique.Agent })
        {
            var act = () => service.TableauDeBordDivisionAsync(new Perimetre(Guid.NewGuid(), role, ["a"], J));
            await act.Should().ThrowAsync<AccesRefuseException>();
        }
    }
}
