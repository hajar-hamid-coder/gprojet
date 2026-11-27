namespace Gprojet.Backend.Contracts.Planification;

/// <summary>Burndown, burnup et flux cumulé (CFD) d'un sprint, un point par jour ouvré.</summary>
public sealed record SuiviSprintDto(SprintDto Sprint, IReadOnlyList<JourSprintDto> Jours);
