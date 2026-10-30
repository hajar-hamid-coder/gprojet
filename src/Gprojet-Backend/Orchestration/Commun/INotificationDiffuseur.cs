using Gprojet.Backend.Contracts.Commun;

namespace Gprojet.Backend.Orchestration.Commun;

/// <summary>Pousse une notification en temps réel à son seul destinataire (implémentée par le hub SignalR de la couche Web).</summary>
public interface INotificationDiffuseur
{
    Task DiffuserAsync(Guid destinataireId, NotificationDto notification, CancellationToken ct = default);
}
