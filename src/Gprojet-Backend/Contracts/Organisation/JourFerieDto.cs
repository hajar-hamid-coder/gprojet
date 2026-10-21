namespace Gprojet.Backend.Contracts.Organisation;

public sealed record JourFerieDto(Guid Id, DateOnly DateFerie, string Libelle, uint Version);
