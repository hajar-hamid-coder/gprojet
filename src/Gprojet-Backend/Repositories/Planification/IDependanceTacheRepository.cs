using Gprojet.Backend.Entities.Planification;

namespace Gprojet.Backend.Repositories.Planification;

/// <summary>Repository des dépendances entre tâches et des dérogations à l'ordre. Le périmètre du projet est contrôlé en amont.</summary>
public interface IDependanceTacheRepository
{
    /// <summary>Dépendances du projet (lecture seule) : le graphe sur lequel on cherche les cycles.</summary>
    Task<IReadOnlyList<DependanceTache>> ListerAsync(Guid projetId, CancellationToken ct = default);

    Task<DependanceTache?> ObtenirAsync(Guid projetId, Guid dependanceId, CancellationToken ct = default);

    /// <summary>Vrai si la paire existe déjà (hors <paramref name="sauf"/>).</summary>
    Task<bool> ExisteAsync(Guid predecesseurId, Guid successeurId, Guid? sauf, CancellationToken ct = default);

    /// <summary>Dépendances entrantes de la tâche, avec le prédécesseur et son statut (lecture seule).</summary>
    Task<IReadOnlyList<DependanceTache>> ListerPredecesseursAsync(Guid successeurId, CancellationToken ct = default);

    /// <summary>Dépendances entrantes de plusieurs tâches, avec le prédécesseur et son statut (lecture seule).</summary>
    Task<IReadOnlyList<DependanceTache>> ListerPredecesseursDeAsync(IReadOnlyCollection<Guid> successeurIds, CancellationToken ct = default);

    Task<IReadOnlyList<DerogationOrdre>> ListerDerogationsAsync(Guid tacheId, CancellationToken ct = default);

    void Ajouter(DependanceTache dependance);

    void Supprimer(DependanceTache dependance);

    void AjouterDerogation(DerogationOrdre derogation);

    void AppliquerVersionAttendue(DependanceTache dependance, uint version);
}
