using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Orchestration.Commun;
using Microsoft.AspNetCore.SignalR;

namespace Gprojet.Backend.Web.Hubs;

public sealed class NotificationDiffuseurSignalR(IHubContext<NotificationsHub> hub) : INotificationDiffuseur
{
    public Task DiffuserAsync(Guid destinataireId, NotificationDto notification, CancellationToken ct = default) =>
        hub.Clients.User(destinataireId.ToString()).SendAsync(NotificationsHub.MethodeClient, notification, ct);
}
