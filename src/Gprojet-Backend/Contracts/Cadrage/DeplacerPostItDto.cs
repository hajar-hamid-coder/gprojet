namespace Gprojet.Backend.Contracts.Cadrage;

/// <summary>Déplacement d'un post-it : nouvelle position et colonne / groupe (nul = hors groupe).</summary>
public sealed record DeplacerPostItDto(decimal PositionX, decimal PositionY, string? Groupe = null);
