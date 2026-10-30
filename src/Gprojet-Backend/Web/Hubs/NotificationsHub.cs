using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace Gprojet.Backend.Web.Hubs;

/// <summary>
/// Canal temps réel des notifications. Serveur vers client uniquement : aucune méthode appelable par un client.
/// L'utilisateur SignalR est l'agent (claim NameIdentifier) : un message n'atteint que ses propres connexions.
/// </summary>
[Authorize]
public sealed class NotificationsHub : Hub
{
    public const string Chemin = "/hubs/notifications";
    public const string MethodeClient = "Notification";
}
