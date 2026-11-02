namespace Gprojet.Backend.Contracts.Modelisation;

/// <summary>Module du format d'échange (clé logique : <see cref="Code"/>).</summary>
public sealed record ModuleEchangeDto(
    string Code,
    string Nom,
    string SchemaBd,
    string Namespace,
    short Ordre,
    IReadOnlyList<EnumerationEchangeDto> Enumerations,
    IReadOnlyList<EntiteEchangeDto> Entites);
