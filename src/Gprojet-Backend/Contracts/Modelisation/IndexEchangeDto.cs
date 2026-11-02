namespace Gprojet.Backend.Contracts.Modelisation;

/// <summary>Index d'une entité du format d'échange.</summary>
public sealed record IndexEchangeDto(string Nom, bool EstUnique, IReadOnlyList<IndexAttributEchangeDto> Attributs);
