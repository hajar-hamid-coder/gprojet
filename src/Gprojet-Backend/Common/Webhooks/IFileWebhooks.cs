namespace Gprojet.Backend.Common.Webhooks;

/// <summary>File d'envoi en mémoire (H-074, sans outbox) : l'orchestrateur dépose, un service d'arrière-plan envoie, la requête n'attend jamais le destinataire.</summary>
public interface IFileWebhooks
{
    void Enfiler(LivraisonWebhook livraison);
}
