namespace Gprojet.Backend.Common;

/// <summary>Absence d'un agent (bornes incluses) ; une demi-journée retire 0,5 jour ouvré à chaque jour couvert.</summary>
public sealed record AbsencePlanCharge(Guid AgentId, DateOnly Debut, DateOnly Fin, bool DemiJournee);
