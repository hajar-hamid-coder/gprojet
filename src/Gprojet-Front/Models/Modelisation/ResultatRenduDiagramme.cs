namespace Gprojet.Front.Models.Modelisation;

/// <summary>Réponse du moteur de rendu (gpMermaid.rendre) : rendu posé dans l'aperçu, ou message de syntaxe (le dernier rendu valide est conservé).</summary>
public sealed record ResultatRenduDiagramme(bool Ok, string? Erreur);
