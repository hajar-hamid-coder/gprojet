using Gprojet.Backend.Entities.Commun;

namespace Gprojet.Backend.Repositories.Commun;

/// <summary>Repository de l'agrégat webhook sortant (table commun.webhook_sortant). Le périmètre du projet est contrôlé en amont.</summary>
public interface IWebhookRepository
{
    void Ajouter(WebhookSortant webhook);

    void Supprimer(WebhookSortant webhook);

    /// <summary>Webhook du projet, suivi ; null s'il est absent ou d'un autre projet.</summary>
    Task<WebhookSortant?> ObtenirAsync(Guid projetId, Guid webhookId, CancellationToken ct = default);

    Task<IReadOnlyList<WebhookSortant>> ListerAsync(Guid projetId, CancellationToken ct = default);

    /// <summary>Webhooks actifs du projet abonnés à cet événement (valeur SQL), sans suivi.</summary>
    Task<IReadOnlyList<WebhookSortant>> ListerActifsAsync(Guid projetId, string evenement, CancellationToken ct = default);
}
