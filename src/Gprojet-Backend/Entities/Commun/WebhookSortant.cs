using Gprojet.Backend.Entities.Projets;

namespace Gprojet.Backend.Entities.Commun;

/// <summary>
/// Table commun.webhook_sortant : abonnement d'un projet à certains de ses événements, livrés en POST signé (HMAC-SHA256) à <see cref="Url"/>.
/// <see cref="Secret"/> n'est jamais renvoyé par l'API après la création.
/// </summary>
public class WebhookSortant : EntiteAuditable
{
    public Guid ProjetId { get; set; }

    public string Nom { get; set; } = null!;

    public string Url { get; set; } = null!;

    public string Secret { get; set; } = null!;

    /// <summary>Valeurs du CHECK de la colonne (TICKET_CREE, TICKET_STATUT_MODIFIE, PHASE_VALIDEE, PHASE_REJETEE).</summary>
    public List<string> Evenements { get; set; } = [];

    public bool EstActif { get; set; } = true;

    public Projet Projet { get; set; } = null!;
}
