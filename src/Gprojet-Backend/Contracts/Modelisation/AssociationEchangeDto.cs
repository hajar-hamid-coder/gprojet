namespace Gprojet.Backend.Contracts.Modelisation;

/// <summary>Association du format d'échange (clé logique : <see cref="NomTechnique"/>), avec ses pattes et ses attributs portés.</summary>
public sealed record AssociationEchangeDto(
    string Nom,
    string NomTechnique,
    NatureAssociationDto Nature,
    RegleSuppressionDto RegleSuppression,
    IReadOnlyList<PatteEchangeDto> Pattes,
    IReadOnlyList<AttributEchangeDto> Attributs,
    string? Description = null);
