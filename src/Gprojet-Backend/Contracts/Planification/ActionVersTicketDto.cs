namespace Gprojet.Backend.Contracts.Planification;

/// <summary>Tâche qui reçoit le ticket créé depuis une action de rétrospective ; type par défaut : amélioration.</summary>
public sealed record ActionVersTicketDto(Guid TacheId, Guid? TypeTicketId = null);
