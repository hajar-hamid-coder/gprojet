namespace Gprojet.Backend.Common.Webhooks;

public interface IEnvoiWebhook
{
    /// <summary>Envoie la livraison signée ; renvoie vrai sur une réponse 2xx. Ne lève pas pour un destinataire injoignable ou refusé.</summary>
    Task<bool> EnvoyerAsync(LivraisonWebhook livraison, CancellationToken ct = default);
}
