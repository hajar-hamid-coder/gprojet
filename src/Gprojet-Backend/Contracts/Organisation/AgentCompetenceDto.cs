namespace Gprojet.Backend.Contracts.Organisation;

/// <param name="Niveau">De 1 (notions) à 5 (expert).</param>
public sealed record AgentCompetenceDto(Guid CompetenceId, string CompetenceCode, string CompetenceLibelle, short Niveau);
