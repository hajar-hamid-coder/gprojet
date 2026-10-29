namespace Gprojet.Backend.Services.Temps;

/// <summary>
/// Ligne du plan de charge en jours-homme. Taux = (charge projet + hors projet) / capacité, en %, absent si la capacité est nulle.
/// <paramref name="TachesSansDates"/> : tâches non terminées exclues de la charge faute de dates prévues exploitables.
/// </summary>
public sealed record LignePlanCharge(
    Guid Id,
    string Libelle,
    NiveauPlanCharge Niveau,
    decimal CapaciteJ,
    decimal ChargeProjetJ,
    decimal HorsProjetJ,
    decimal? TauxPct,
    StatutOccupation Statut,
    int TachesSansDates);
