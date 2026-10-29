namespace Gprojet.Backend.Services.Planification;

/// <summary>Comparaison baseline / planifié / réel d'une tâche ou d'une phase ; écarts = actuel − baseline, en jours ouvrés (charge en heures).</summary>
public sealed record LigneComparaison(
    Guid Id,
    Guid? PhaseId,
    string? CodeWbs,
    string Libelle,
    EtatComparaison Etat,
    PhotoPlanning? Baseline,
    PhotoPlanning? Prevu,
    DateOnly? DebutReel,
    DateOnly? FinReelle,
    decimal? ResteH,
    int? EcartDebutJ,
    int? EcartFinJ,
    decimal? EcartChargeH,
    int? EcartDebutReelJ,
    int? EcartFinReelleJ);
