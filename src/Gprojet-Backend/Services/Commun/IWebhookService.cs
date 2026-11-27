using Gprojet.Backend.Entities.Commun;
using Gprojet.Backend.Entities.Projets;

namespace Gprojet.Backend.Services.Commun;

/// <summary>
/// Webhooks sortants d'un projet (P16-T05). Gestion : chef de projet ou chef (et délégataires du droit d'affecter) de l'entité détentrice (403) ;
/// projet clos ou archivé : 422 ; URL non publique (réseau interne, loopback, métadonnées) : 400. Aucun enregistrement ici.
/// </summary>
public interface IWebhookService
{
    /// <summary>Ajoute le webhook (nom, URL, événements, activation posés) au projet et renvoie son secret de signature en clair (affiché une fois).</summary>
    Task<string> CreerAsync(Projet projet, WebhookSortant saisie, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    /// <summary>Remplace nom, URL, événements et activation ; le secret ne change pas.</summary>
    Task ModifierAsync(Projet projet, WebhookSortant existant, WebhookSortant saisie, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    Task SupprimerAsync(Projet projet, WebhookSortant webhook, Guid acteurId, DateOnly jour, CancellationToken ct = default);
}
