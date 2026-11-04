namespace Gprojet.Backend.Contracts.Generation;

/// <summary>Erreur de génération : template, élément rendu, message et position dans le template quand elle est connue.</summary>
public sealed record ErreurGenerationDto(string Template, string? Element, string Message, int? Ligne, int? Colonne);
