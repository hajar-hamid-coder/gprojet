using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Planification;

namespace Gprojet.Backend.Repositories.Planification;

/// <summary>Repository de l'agrégat Tâche. Le périmètre du projet est contrôlé en amont.</summary>
public interface ITacheRepository
{
    /// <summary>Tâches du projet par ordre de phase puis de tâche (lecture seule).</summary>
    Task<IReadOnlyList<Tache>> ListerAsync(Guid projetId, CancellationToken ct = default);

    /// <summary>Tâches de la phase suivies avec leur phase, par ordre : servent à renuméroter.</summary>
    Task<List<Tache>> ListerSuiviesDeLaPhaseAsync(Guid phaseId, CancellationToken ct = default);

    /// <summary>Tâches du projet suivies avec leur phase : servent à recalculer les codes WBS quand les phases bougent.</summary>
    Task<List<Tache>> ListerSuiviesDuProjetAsync(Guid projetId, CancellationToken ct = default);

    /// <summary>Tâches du projet suivies avec leur responsable (capacité) : le planning y écrit dates prévues, marges et criticité.</summary>
    Task<List<Tache>> ListerPourPlanningAsync(Guid projetId, CancellationToken ct = default);

    /// <summary>Tâches du responsable, de catégorie A_FAIRE, dans un projet EN_COURS de son périmètre, avec projet et statut (lecture seule).</summary>
    Task<IReadOnlyList<Tache>> ListerAFaireDuResponsableAsync(Guid agentId, Perimetre perimetre, CancellationToken ct = default);

    /// <summary>Identifiants des tâches du projet dont le statut est de catégorie TERMINE.</summary>
    Task<HashSet<Guid>> ListerIdsTermineesAsync(Guid projetId, CancellationToken ct = default);

    Task<Tache?> ObtenirAsync(Guid projetId, Guid tacheId, CancellationToken ct = default);

    /// <summary>Vrai si un ticket, un temps saisi ou une dépendance référence la tâche.</summary>
    Task<bool> EstReferenceeAsync(Guid tacheId, CancellationToken ct = default);

    /// <summary>Statut initial du workflow de tâche par défaut, ou null s'il n'existe pas.</summary>
    Task<Guid?> StatutInitialIdAsync(CancellationToken ct = default);

    void Ajouter(Tache tache);

    void Supprimer(Tache tache);

    void AppliquerVersionAttendue(Tache tache, uint version);
}
