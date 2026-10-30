namespace Gprojet.Backend.Contracts.Commun;

/// <summary>Notification du destinataire courant ; <paramref name="Type"/> = code stable (AFFECTATION_RECUE, MENTION…), localisé par le front.</summary>
public sealed record NotificationDto(Guid Id, string Type, string Titre, string? Message, string? Lien, bool EstLue, DateTimeOffset CreeLe);
