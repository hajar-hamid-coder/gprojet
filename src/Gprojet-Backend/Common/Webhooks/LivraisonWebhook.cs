namespace Gprojet.Backend.Common.Webhooks;

/// <summary>Un envoi à faire : <see cref="Secret"/> sert à signer et n'est jamais journalisé.</summary>
public sealed record LivraisonWebhook(Guid Id, Guid WebhookId, string Url, string Secret, string Evenement, string Corps);
