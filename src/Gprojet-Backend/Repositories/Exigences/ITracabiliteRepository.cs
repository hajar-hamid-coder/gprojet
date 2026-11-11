using Gprojet.Backend.Common;

namespace Gprojet.Backend.Repositories.Exigences;

/// <summary>
/// Requête de lecture dédiée de la matrice de traçabilité (projections, sans mapping). Le périmètre du projet est contrôlé en amont.
/// Nombre FIXE de requêtes SQL quel que soit le volume : exigences, écrans, liens, commentaires GitLab des tickets liés.
/// </summary>
public interface ITracabiliteRepository
{
    /// <summary>
    /// Exigences courantes et écrans du projet, au plus <paramref name="plafond"/> + 1 de chaque (l'appelant détecte le dépassement), liens dont la cible
    /// (écran, ticket, entité du modèle, règle de gestion) est du même projet et non supprimée, et merge requests déduites des commentaires
    /// <c>[gitlab:chemin!iid]</c> des tickets liés.
    /// </summary>
    Task<DonneesTracabilite> ChargerAsync(Guid projetId, int plafond, CancellationToken ct = default);
}
