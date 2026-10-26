using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Projets;

namespace Gprojet.Backend.Repositories.Projets;

/// <summary>Repository de l'agrégat Projet (le projet et ses phases). Toute lecture passe par le périmètre.</summary>
public interface IProjetRepository
{
    /// <summary>Projet visible dans <paramref name="perimetre"/>, avec ses phases par ordre croissant (lecture seule), sinon null.</summary>
    Task<Projet?> ObtenirAsync(Guid id, Perimetre perimetre, CancellationToken ct = default);

    /// <summary>Paramètre <c>projet.prefixe_code</c> ; « PRJ » s'il est absent ou vide.</summary>
    Task<string> ObtenirPrefixeCodeAsync(CancellationToken ct = default);

    void Ajouter(Projet projet);
}
