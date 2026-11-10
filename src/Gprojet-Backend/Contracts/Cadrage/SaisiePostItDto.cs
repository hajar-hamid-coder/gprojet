namespace Gprojet.Backend.Contracts.Cadrage;

/// <summary>Création ou modification du texte d'un post-it. Texte brut : jamais interprété comme du HTML.</summary>
public sealed record SaisiePostItDto(string Libelle, string? Groupe = null, decimal PositionX = 0, decimal PositionY = 0);
