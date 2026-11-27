namespace Gprojet.Backend.Contracts.Commun;

/// <summary>Webhook sortant d'un projet : URL HTTPS publique du destinataire et événements souhaités.</summary>
public sealed record SaisieWebhookDto(string Nom, string Url, IReadOnlyList<EvenementWebhook> Evenements, bool EstActif = true);
