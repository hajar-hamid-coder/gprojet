using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Commun;

namespace Gprojet.Backend.Repositories.Commun;

/// <summary>Repository de l'agrégat Notification (notifications et préférences de leur destinataire).</summary>
public interface INotificationRepository
{
    void Ajouter(Notification notification);

    void AjouterPreference(PreferenceNotification preference);

    /// <summary>Notifications du destinataire, les plus récentes d'abord (sans suivi).</summary>
    Task<PageResultat<Notification>> ListerAsync(Guid destinataireId, bool nonLuesSeulement, PageRequete page, CancellationToken ct = default);

    Task<int> CompterNonLuesAsync(Guid destinataireId, CancellationToken ct = default);

    /// <summary>Notification suivie, uniquement si elle appartient au destinataire.</summary>
    Task<Notification?> ObtenirAsync(Guid id, Guid destinataireId, CancellationToken ct = default);

    /// <summary>Notifications non lues du destinataire (suivies).</summary>
    Task<IReadOnlyList<Notification>> ListerNonLuesSuiviesAsync(Guid destinataireId, CancellationToken ct = default);

    /// <summary>Préférences suivies de l'agent.</summary>
    Task<IReadOnlyList<PreferenceNotification>> ListerPreferencesAsync(Guid agentId, CancellationToken ct = default);

    Task<bool> TypeActifAsync(Guid agentId, string type, CancellationToken ct = default);

    /// <summary>Notifications non lues des agents actifs (types actifs seulement), avec leur destinataire, sans suivi : base du résumé quotidien.</summary>
    Task<IReadOnlyList<Notification>> ListerNonLuesActifsAsync(CancellationToken ct = default);

    /// <summary>Chef du projet s'il est un agent actif, sinon null.</summary>
    Task<Guid?> ChefProjetActifAsync(Guid projetId, CancellationToken ct = default);

    /// <summary>Responsable de l'entité s'il est un agent actif, sinon null.</summary>
    Task<Guid?> ResponsableActifAsync(Guid entiteId, CancellationToken ct = default);
}
