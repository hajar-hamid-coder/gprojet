namespace Gprojet.Backend.Contracts.Commun;

/// <summary>Webhook sortant tel que listé : le secret de signature n'y figure jamais.</summary>
public sealed record WebhookDto(Guid Id, Guid ProjetId, string Nom, string Url, IReadOnlyList<EvenementWebhook> Evenements, bool EstActif);
