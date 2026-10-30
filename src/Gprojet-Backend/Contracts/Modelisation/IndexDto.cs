namespace Gprojet.Backend.Contracts.Modelisation;

public sealed record IndexDto(Guid Id, Guid EntiteId, string Nom, bool EstUnique, uint Version, IReadOnlyList<IndexAttributDto> Attributs);
