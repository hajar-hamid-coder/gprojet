namespace Gprojet.Backend.Services.Modelisation;

/// <summary>Nœud d'un diagramme mis en page : centre (<see cref="X"/>, <see cref="Y"/>), taille et lignes de texte (titre d'abord).</summary>
public sealed record NoeudSchema(IReadOnlyList<string> Lignes, double X, double Y, double Largeur, double Hauteur, bool EstAssociation);
