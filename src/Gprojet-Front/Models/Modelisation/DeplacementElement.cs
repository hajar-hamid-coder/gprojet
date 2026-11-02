namespace Gprojet.Front.Models.Modelisation;

/// <summary>Fin de glisser d'un nœud (ou saisie clavier de la position) : nouvelle position du centre de l'élément.</summary>
public sealed record DeplacementElement(Guid ElementId, decimal X, decimal Y);
