namespace Gprojet.Backend.Contracts.Commun;

/// <summary>Verdict de l'analyseur : <paramref name="Position"/> (à partir de 1) désigne le caractère fautif de la requête quand elle est invalide.</summary>
public sealed record AnalyseRequeteDto(bool Valide, string? Message, int? Position);
