using Gprojet.Backend.Entities;
using Gprojet.Backend.Entities.Modelisation;

namespace Gprojet.Backend.Repositories.Modelisation;

/// <summary>
/// Repository de l'agrégat « diagramme » (diagramme et éléments placés). Lectures bornées par le modèle : un diagramme d'un autre modèle
/// est introuvable (null). Le périmètre du projet est contrôlé en amont.
/// </summary>
public interface IDiagrammeRepository
{
    void Ajouter(EntiteAuditable entite);

    /// <summary>Suppression logique (convertie par l'intercepteur d'audit).</summary>
    void Supprimer(EntiteAuditable entite);

    /// <summary>Jeton de concurrence attendu (xmin lu par le client).</summary>
    void AppliquerVersionAttendue(EntiteAuditable entite, uint version);

    /// <summary>Diagrammes du modèle (par type puis nom) avec leurs éléments, non suivis.</summary>
    Task<IReadOnlyList<Diagramme>> ListerAsync(Guid modeleId, CancellationToken ct = default);

    /// <summary>Diagramme du modèle avec ses éléments (suivis).</summary>
    Task<Diagramme?> ObtenirAsync(Guid modeleId, Guid diagrammeId, CancellationToken ct = default);
}
