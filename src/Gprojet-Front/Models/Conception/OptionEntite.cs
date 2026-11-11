namespace Gprojet.Front.Models.Conception;

/// <summary>Entité d'un modèle du projet proposée pour lier un écran (le libellé porte le modèle et sa version).</summary>
public sealed record OptionEntite(Guid ModeleId, Guid EntiteId, string Libelle);
