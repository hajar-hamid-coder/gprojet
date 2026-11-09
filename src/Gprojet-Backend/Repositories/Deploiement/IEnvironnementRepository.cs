using Gprojet.Backend.Entities.Deploiement;

namespace Gprojet.Backend.Repositories.Deploiement;

/// <summary>Environnements des projets. L'appelant a déjà vérifié la visibilité du projet (périmètre).</summary>
public interface IEnvironnementRepository
{
    Task<IReadOnlyList<Environnement>> ListerAsync(Guid projetId, CancellationToken ct = default);

    Task<Environnement?> ObtenirAsync(Guid projetId, Guid environnementId, CancellationToken ct = default);

    /// <summary>Vrai si le projet a déjà un environnement de ce type (hors <paramref name="sauf"/>).</summary>
    Task<bool> ExisteTypeAsync(Guid projetId, TypeEnvironnement type, Guid? sauf, CancellationToken ct = default);

    /// <summary>Tous les environnements non supprimés qui ont une URL, tous projets confondus : réservé à la sonde système, jamais exposé à un utilisateur.</summary>
    Task<IReadOnlyList<Environnement>> ListerSondablesAsync(CancellationToken ct = default);

    void Ajouter(Environnement environnement);

    void Supprimer(Environnement environnement);
}
