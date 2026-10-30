namespace Gprojet.Backend.Contracts.Commun;

/// <summary>Réglage d'un type de notification ; un type sans réglage est actif.</summary>
public sealed record PreferenceNotificationDto(string Type, bool EstActive);
