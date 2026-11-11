namespace Gprojet.Backend.Contracts.Exigences;

/// <summary>Trous de la matrice (ordre déterministe : type, puis numéro ou nom) et totaux par type.</summary>
public sealed record TrousTracabiliteDto(IReadOnlyList<TrouTracabiliteDto> Trous, IReadOnlyList<TotalTrousDto> Totaux, int Total);
