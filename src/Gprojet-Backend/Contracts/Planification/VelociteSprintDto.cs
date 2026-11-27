namespace Gprojet.Backend.Contracts.Planification;

/// <summary>Points engagés et terminés d'un sprint clôturé.</summary>
public sealed record VelociteSprintDto(Guid SprintId, int Numero, string Nom, decimal PointsEngages, decimal PointsTermines);
