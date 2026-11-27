using Gprojet.Backend.Contracts.Projets;

namespace Gprojet.Backend.Contracts.Planification;

/// <summary>Règle d'automatisation d'un projet, avec ses actions dans l'ordre d'exécution.</summary>
public sealed record RegleAutomatisationDto(
    Guid Id,
    Guid ProjetId,
    string Nom,
    bool EstActive,
    DeclencheurDeRegle Declencheur,
    Guid? SiStatutId,
    PrioriteProjet? SiPriorite,
    Guid? SiTypeTicketId,
    bool? SiBloquant,
    int? SiJoursInactif,
    IReadOnlyList<ActionAutomatisationDto> Actions);
