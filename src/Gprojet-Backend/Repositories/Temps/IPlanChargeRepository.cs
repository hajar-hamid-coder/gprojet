using Gprojet.Backend.Common;

namespace Gprojet.Backend.Repositories.Temps;

/// <summary>Lecture de reporting du plan de charge (projections, sans mapping). Le périmètre est appliqué en amont par le service.</summary>
public interface IPlanChargeRepository
{
    /// <summary>Toutes les entités non supprimées, par chemin.</summary>
    Task<IReadOnlyList<EntitePlanCharge>> ListerEntitesAsync(CancellationToken ct = default);

    /// <summary>Données de la période [debut, fin] pour les agents actifs rattachés aux entités données.</summary>
    Task<DonneesPlanCharge> ChargerAsync(IReadOnlyCollection<Guid> entiteIds, DateOnly debut, DateOnly fin, CancellationToken ct = default);
}
