namespace Gprojet.Backend.Contracts.Temps;

/// <summary>
/// Capacité, charge projet et hors projet en jours-homme ; taux d'occupation en % (absent si la capacité est nulle) ;
/// tâches non terminées exclues faute de dates prévues.
/// </summary>
public sealed record LignePlanChargeDto(
    Guid Id,
    string Libelle,
    NiveauDePlanCharge Niveau,
    decimal CapaciteJ,
    decimal ChargeProjetJ,
    decimal HorsProjetJ,
    decimal? TauxPct,
    StatutDOccupation Statut,
    int TachesSansDates);
