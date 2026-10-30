namespace Gprojet.Backend.Contracts.Modelisation;

public sealed record SaisieEnumerationDto(
    Guid ModuleId,
    string Nom,
    string NomTechnique,
    StockageEnumerationDto Stockage = StockageEnumerationDto.Texte,
    string? Description = null,
    uint Version = 0);
