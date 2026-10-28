using Gprojet.Backend.Contracts.Projets;

namespace Gprojet.Backend.Contracts.Planification;

/// <summary>Tâche d'un projet. <see cref="CodeWbs"/> = « ordre de la phase . ordre de la tâche », recalculé par le serveur.</summary>
public sealed record TacheDto(
    Guid Id,
    Guid ProjetId,
    Guid PhaseId,
    string CodeWbs,
    string Titre,
    string? Description,
    short Ordre,
    ModeDExecution ModeExecution,
    PrioriteProjet Priorite,
    Guid StatutId,
    Guid? ResponsableId,
    DateOnly? DateDebutPrevue,
    DateOnly? DateFinPrevue,
    decimal? ChargeOptimisteH,
    decimal? ChargeEstimeeH,
    decimal? ChargePessimisteH,
    decimal? ResteAFaireH,
    decimal AvancementPct,
    bool EstCritique,
    bool EstRecurrente,
    string? RegleRecurrence,
    uint Version);
