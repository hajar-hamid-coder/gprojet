using Gprojet.Backend.Contracts.Projets;

namespace Gprojet.Backend.Contracts.Planification;

/// <summary>
/// Création (<see cref="PhaseId"/> obligatoire ; <see cref="Ordre"/> = position dans la phase, fin de liste si absent) ou modification
/// (<see cref="PhaseId"/> et <see cref="Ordre"/> ignorés : voir le déplacement ; <see cref="Version"/> exigée).
/// Estimation à trois points : O, M et P ensemble (O ≤ M ≤ P), la charge estimée vaut alors (O + 4M + P) / 6 ; sinon
/// <see cref="ChargeEstimeeH"/> est prise telle quelle. Une tâche récurrente exige sa règle (RRULE), stockée sans génération.
/// </summary>
public sealed record SaisieTacheDto(
    string Titre,
    Guid? PhaseId = null,
    string? Description = null,
    ModeDExecution ModeExecution = ModeDExecution.Sequentielle,
    PrioriteProjet Priorite = PrioriteProjet.Normale,
    Guid? ResponsableId = null,
    DateOnly? DateDebutPrevue = null,
    DateOnly? DateFinPrevue = null,
    decimal? ChargeOptimisteH = null,
    decimal? ChargeProbableH = null,
    decimal? ChargePessimisteH = null,
    decimal? ChargeEstimeeH = null,
    bool EstRecurrente = false,
    string? RegleRecurrence = null,
    short? Ordre = null,
    uint Version = 0);
