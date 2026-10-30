using Gprojet.Backend.Entities.Organisation;

namespace Gprojet.Backend.Entities.Commun;

/// <summary>Table commun.preference_notification : réglage d'un type de notification par un agent (absent = actif).</summary>
public class PreferenceNotification : EntiteAuditable
{
    public Guid AgentId { get; set; }

    public string Type { get; set; } = null!;

    public bool EstActive { get; set; } = true;

    public Agent Agent { get; set; } = null!;
}
