using Gprojet.Backend.Entities.Commun;
using Gprojet.Backend.Entities.Organisation;

namespace Gprojet.Backend.Services.Commun;

/// <summary>Les notifications non lues d'un agent (plus récentes d'abord).</summary>
public sealed record ResumeNotifications(Agent Destinataire, IReadOnlyList<Notification> Notifications);
