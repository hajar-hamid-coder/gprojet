namespace Gprojet.Backend.Services.Generation;

/// <summary>
/// Erreur de génération : template en cause, élément rendu (<c>entite:module.nom</c>, <c>module:code</c>, null pour la portée MODELE ou une erreur
/// de syntaxe), message et position 1-based dans le template (contenu ou chemin de sortie) quand elle est connue.
/// </summary>
public sealed record ErreurGeneration(string Template, string? Element, string Message, int? Ligne = null, int? Colonne = null);
