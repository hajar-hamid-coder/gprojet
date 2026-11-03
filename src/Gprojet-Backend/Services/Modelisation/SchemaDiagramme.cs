namespace Gprojet.Backend.Services.Modelisation;

/// <summary>Diagramme MCD / classes prêt à être dessiné (SVG, PDF) : nœuds, traits et cadre englobant.</summary>
public sealed record SchemaDiagramme(string Titre, IReadOnlyList<NoeudSchema> Noeuds, IReadOnlyList<LienSchema> Liens)
{
    private const double Marge = 24;

    public double MinX => Noeuds.Count == 0 ? 0 : Noeuds.Min(n => n.X - n.Largeur / 2) - Marge;

    public double MinY => Noeuds.Count == 0 ? 0 : Noeuds.Min(n => n.Y - n.Hauteur / 2) - Marge;

    public double Largeur => Noeuds.Count == 0 ? 200 : Noeuds.Max(n => n.X + n.Largeur / 2) + Marge - MinX;

    public double Hauteur => Noeuds.Count == 0 ? 100 : Noeuds.Max(n => n.Y + n.Hauteur / 2) + Marge - MinY;
}
