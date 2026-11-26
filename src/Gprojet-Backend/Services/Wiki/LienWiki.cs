namespace Gprojet.Backend.Services.Wiki;

/// <summary>Lien résolu d'une page ; <paramref name="Titre"/> nul si l'élément est inconnu ou hors périmètre.</summary>
public sealed record LienWiki(string Type, string Reference, string? Titre);
