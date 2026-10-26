namespace Gprojet.Backend.Contracts.Projets;

public sealed record TypeProjetDto(Guid Id, string Code, string Libelle, string? Description, bool Actif, uint Version);
