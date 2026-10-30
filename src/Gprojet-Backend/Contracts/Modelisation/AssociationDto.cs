namespace Gprojet.Backend.Contracts.Modelisation;

public sealed record AssociationDto(
    Guid Id,
    Guid ModeleId,
    string Nom,
    string NomTechnique,
    NatureAssociationDto Nature,
    RegleSuppressionDto RegleSuppression,
    string? Description,
    uint Version,
    IReadOnlyList<PatteDto> Pattes);
