namespace Gprojet.Backend.Contracts.Planification;

/// <summary>Vote d'un agent ; <see cref="Valeur"/> n'est donnée qu'après la révélation (et à son auteur avant elle).</summary>
public sealed record VotePokerDto(Guid AgentId, decimal? Valeur);
