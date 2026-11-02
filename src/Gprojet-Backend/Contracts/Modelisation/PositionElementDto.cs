namespace Gprojet.Backend.Contracts.Modelisation;

/// <summary>Nouvelle position (et taille éventuelle) d'un élément de diagramme ; ne touche jamais l'élément sémantique.</summary>
public sealed record PositionElementDto(decimal X, decimal Y, decimal? Largeur = null, decimal? Hauteur = null, uint Version = 0);
