namespace Gprojet.Backend.Contracts.Exigences;

/// <summary>Nombre de trous d'un type ; <c>Actif</c> faux : type désactivé (maillon non modélisé), jamais émis.</summary>
public sealed record TotalTrousDto(TypeDeTrouTracabilite Type, int Nombre, bool Actif);
