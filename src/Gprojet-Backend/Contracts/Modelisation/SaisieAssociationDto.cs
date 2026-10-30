namespace Gprojet.Backend.Contracts.Modelisation;

public sealed record SaisieAssociationDto(
    string Nom,
    string NomTechnique,
    NatureAssociationDto Nature = NatureAssociationDto.Association,
    RegleSuppressionDto RegleSuppression = RegleSuppressionDto.Restrict,
    string? Description = null,
    uint Version = 0);
