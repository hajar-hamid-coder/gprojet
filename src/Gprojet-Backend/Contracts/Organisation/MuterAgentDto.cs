namespace Gprojet.Backend.Contracts.Organisation;

/// <summary>La mutation prend effet aujourd'hui : l'ancien rattachement est clos la veille, le nouveau s'ouvre ce jour.</summary>
public sealed record MuterAgentDto(Guid NouvelleEntiteId, string? Motif, uint Version);
