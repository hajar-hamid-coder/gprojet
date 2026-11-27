namespace Gprojet.Backend.Common.Reporting;

/// <summary>
/// Diagramme inclus dans un livrable. Word : <paramref name="Svg"/> (MCD / classes, dimensions en points) ou, à défaut, le texte source ;
/// PDF : pages de <paramref name="Pdf"/> ajoutées en annexe (rendu existant de l'export de diagramme).
/// </summary>
public sealed record FigureLivrable(string Titre, string? Svg, double Largeur, double Hauteur, string? Source, byte[] Pdf);
