namespace Gprojet.Backend.Contracts.Planification;

/// <summary>
/// Ligne de comparaison d'une tâche ou d'une phase. Écarts = actuel moins baseline : positifs = retard / charge en plus ; jours ouvrés
/// du calendrier de l'organisation. <see cref="Prevu"/> = planning actuel (null si la tâche a disparu), <see cref="Baseline"/> = photo
/// (null si ajoutée depuis). Réel : dates réelles et reste à faire actuels.
/// </summary>
public sealed record LigneComparaisonDto(
    Guid Id,
    Guid? PhaseId,
    string? CodeWbs,
    string Libelle,
    EtatDeComparaison Etat,
    PhotoPlanningDto? Baseline,
    PhotoPlanningDto? Prevu,
    DateOnly? DebutReel,
    DateOnly? FinReelle,
    decimal? ResteH,
    int? EcartDebutJ,
    int? EcartFinJ,
    decimal? EcartChargeH,
    int? EcartDebutReelJ,
    int? EcartFinReelleJ);
