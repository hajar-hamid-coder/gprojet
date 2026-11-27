using Gprojet.Backend.Entities.Organisation;

namespace Gprojet.Backend.Entities.Planification;

/// <summary>Table planif.sprint_membre : disponibilité (jours-homme) d'un agent sur un sprint.</summary>
public class SprintMembre : EntiteAuditable
{
    public Guid SprintId { get; set; }

    public Guid AgentId { get; set; }

    public decimal DisponibiliteJh { get; set; }

    public Sprint Sprint { get; set; } = null!;

    public Agent Agent { get; set; } = null!;
}
