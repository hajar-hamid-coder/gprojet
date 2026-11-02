namespace Gprojet.Front.Models.Modelisation;

/// <summary>Nœud transmis au canevas : <see cref="Id"/> = identifiant de l'élément de diagramme ; position = centre du nœud.</summary>
public sealed record NoeudDiagramme(string Id, string Libelle, decimal X, decimal Y, string Forme)
{
    public const string FormeEntite = "entite";

    public const string FormeAssociation = "association";
}
