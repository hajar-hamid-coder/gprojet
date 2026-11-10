using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Deploiement;

namespace Gprojet.Backend.Repositories.Deploiement;

/// <summary>Exécutions de déploiement. L'appelant a déjà vérifié la visibilité du projet (périmètre).</summary>
public interface IDeploiementRepository
{
    /// <summary>Historique du projet (environnement et déployeur chargés), du plus récent au plus ancien ; filtre facultatif par environnement.</summary>
    Task<PageResultat<ExecutionDeploiement>> ListerAsync(Guid projetId, Guid? environnementId, PageRequete page, CancellationToken ct = default);

    /// <summary>Exécution du projet (environnement et déployeur chargés) ; null si elle appartient à un autre projet.</summary>
    Task<ExecutionDeploiement?> ObtenirAsync(Guid projetId, Guid id, CancellationToken ct = default);

    Task<bool> ExisteEnCoursAsync(Guid environnementId, CancellationToken ct = default);

    /// <summary>Dernière exécution réussie de l'environnement ; null s'il n'y en a pas.</summary>
    Task<ExecutionDeploiement?> DerniereReussieAsync(Guid environnementId, CancellationToken ct = default);

    /// <summary>Vrai si une exécution PROD attend déjà son approbation sur l'environnement (statut PLANIFIE).</summary>
    Task<bool> ExisteEnAttenteAsync(Guid environnementId, CancellationToken ct = default);

    /// <summary>Dernière exécution réussie de l'environnement dont la version diffère de <paramref name="versionActuelle"/> ; null s'il n'y en a pas.</summary>
    Task<ExecutionDeploiement?> PrecedenteReussieAsync(Guid environnementId, string versionActuelle, CancellationToken ct = default);

    /// <summary>Exécution portant ce pipeline GitLab (suivie par le contexte, pour mise à jour).</summary>
    Task<ExecutionDeploiement?> ObtenirParPipelineAsync(string pipelineId, CancellationToken ct = default);

    /// <summary>Exécutions de l'environnement dont l'instant (fin, à défaut début) est postérieur ou égal à <paramref name="depuis"/> : lecture seule pour les indicateurs.</summary>
    Task<IReadOnlyList<ExecutionDeploiement>> ListerDepuisAsync(Guid environnementId, DateTimeOffset depuis, CancellationToken ct = default);

    void Ajouter(ExecutionDeploiement execution);
}
