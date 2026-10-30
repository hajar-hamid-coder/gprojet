using Gprojet.Backend.Common;
using Gprojet.Backend.Common.Evenements;
using Gprojet.Backend.Entities.Commun;

namespace Gprojet.Backend.Services.Commun;

/// <summary>
/// Notifications des agents. Le destinataire est toujours la personne directement concernée par l'événement (jamais un élargissement à sa
/// hiérarchie) et jamais son auteur ; le contenu ne porte que des libellés que ce destinataire peut déjà voir. Ne valide pas la transaction.
/// </summary>
public interface INotificationService
{
    /// <summary>Crée les notifications d'un événement (types désactivés par le destinataire exclus) ; vide pour un événement non géré.</summary>
    Task<IReadOnlyList<Notification>> CreerPourAsync(IEvenementDomaine evenement, CancellationToken ct = default);

    Task<PageResultat<Notification>> ListerAsync(Guid agentId, bool nonLuesSeulement, PageRequete page, CancellationToken ct = default);

    Task<int> CompterNonLuesAsync(Guid agentId, CancellationToken ct = default);

    /// <summary>Marque lue une notification de l'agent ; celle d'un autre est introuvable (404).</summary>
    Task MarquerLueAsync(Guid agentId, Guid id, CancellationToken ct = default);

    Task MarquerToutLuAsync(Guid agentId, CancellationToken ct = default);

    /// <summary>Un réglage par type connu (actif par défaut).</summary>
    Task<IReadOnlyList<(string Type, bool EstActive)>> ListerPreferencesAsync(Guid agentId, CancellationToken ct = default);

    /// <summary>Type inconnu : RequeteInvalideException.</summary>
    Task DefinirPreferenceAsync(Guid agentId, string type, bool estActive, CancellationToken ct = default);

    /// <summary>Notifications non lues par agent actif, pour le résumé quotidien.</summary>
    Task<IReadOnlyList<ResumeNotifications>> ComposerResumesAsync(CancellationToken ct = default);
}
