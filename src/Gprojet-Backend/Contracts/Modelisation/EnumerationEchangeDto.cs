namespace Gprojet.Backend.Contracts.Modelisation;

/// <summary>Énumération du format d'échange (clé logique : module + <see cref="NomTechnique"/>).</summary>
public sealed record EnumerationEchangeDto(
    string Nom,
    string NomTechnique,
    StockageEnumerationDto Stockage,
    IReadOnlyList<ValeurEnumerationEchangeDto> Valeurs,
    string? Description = null);
