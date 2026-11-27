namespace Gprojet.Backend.Contracts.Commun;

/// <summary>Réponse de création : <see cref="Secret"/> (clé HMAC-SHA256 de la signature) n'est affiché qu'une fois.</summary>
public sealed record WebhookCreeDto(WebhookDto Webhook, string Secret);
