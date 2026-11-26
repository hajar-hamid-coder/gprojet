using Gprojet.Backend.Entities.Qualite;

namespace Gprojet.Backend.Repositories.Qualite;

/// <summary>Plans, cas, campagnes et exécutions de test d'un projet. L'appelant a déjà vérifié la visibilité du projet (périmètre).</summary>
public interface IRecetteRepository
{
    Task<IReadOnlyList<PlanTest>> ListerPlansAsync(Guid projetId, CancellationToken ct = default);

    /// <summary>Nombre de cas (tous statuts) par plan du projet.</summary>
    Task<IReadOnlyDictionary<Guid, int>> CompterCasParPlanAsync(Guid projetId, CancellationToken ct = default);

    Task<PlanTest?> ObtenirPlanAsync(Guid projetId, Guid planId, CancellationToken ct = default);

    Task<IReadOnlyList<CasTest>> ListerCasAsync(Guid projetId, Guid planId, CancellationToken ct = default);

    Task<CasTest?> ObtenirCasAsync(Guid projetId, Guid casId, CancellationToken ct = default);

    /// <summary>Critères d'acceptation déjà à l'origine d'un cas du plan.</summary>
    Task<HashSet<Guid>> CriteresDejaCouvertsAsync(Guid planId, CancellationToken ct = default);

    Task<IReadOnlyList<CampagneTest>> ListerCampagnesAsync(Guid projetId, Guid? planId, CancellationToken ct = default);

    /// <summary>Campagne avec son environnement.</summary>
    Task<CampagneTest?> ObtenirCampagneAsync(Guid projetId, Guid campagneId, CancellationToken ct = default);

    Task<IReadOnlyList<ExecutionTest>> ListerExecutionsAsync(Guid campagneId, CancellationToken ct = default);

    /// <summary>Exécutions « non exécutées » de la campagne, suivies par le contexte (modifiables).</summary>
    Task<IReadOnlyList<ExecutionTest>> ListerExecutionsEnAttenteAsync(Guid campagneId, CancellationToken ct = default);

    /// <summary>Exécution de la campagne avec son cas.</summary>
    Task<ExecutionTest?> ObtenirExecutionAsync(Guid campagneId, Guid executionId, CancellationToken ct = default);

    /// <summary>Cas actifs du projet avec leur exigence (la couverture se raisonne par numéro d'exigence).</summary>
    Task<IReadOnlyList<CasTest>> ListerCasActifsAvecExigenceAsync(Guid projetId, CancellationToken ct = default);

    /// <summary>Dernier résultat (hors « non exécuté ») de chaque cas du projet, toutes campagnes confondues.</summary>
    Task<IReadOnlyDictionary<Guid, StatutExecutionTest>> DerniersResultatsAsync(Guid projetId, CancellationToken ct = default);

    Task<bool> EnvironnementDuProjetAsync(Guid projetId, Guid environnementId, CancellationToken ct = default);

    /// <summary>Prochains numéros PT / CT / CAM du projet, sous verrou transactionnel (supprimés compris).</summary>
    Task<int> ProchainNumeroPlanAsync(Guid projetId, CancellationToken ct = default);

    Task<int> ProchainNumeroCasAsync(Guid projetId, CancellationToken ct = default);

    Task<int> ProchainNumeroCampagneAsync(Guid projetId, CancellationToken ct = default);

    void AjouterPlan(PlanTest plan);

    void AjouterCas(CasTest cas);

    void AjouterCampagne(CampagneTest campagne);

    void AjouterExecution(ExecutionTest execution);
}
