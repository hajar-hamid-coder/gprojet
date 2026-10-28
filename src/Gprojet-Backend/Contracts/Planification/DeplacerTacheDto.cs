namespace Gprojet.Backend.Contracts.Planification;

/// <summary>Nouvelle position (1..n) de la tâche dans la phase cible (la sienne si <see cref="PhaseId"/> est absent) ; trop grande = en dernier.</summary>
public sealed record DeplacerTacheDto(short Ordre, Guid? PhaseId = null);
