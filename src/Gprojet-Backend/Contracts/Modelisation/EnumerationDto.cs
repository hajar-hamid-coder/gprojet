namespace Gprojet.Backend.Contracts.Modelisation;

public sealed record EnumerationDto(
    Guid Id,
    Guid ModuleId,
    string Nom,
    string NomTechnique,
    StockageEnumerationDto Stockage,
    string? Description,
    uint Version,
    IReadOnlyList<ValeurEnumerationDto> Valeurs);
