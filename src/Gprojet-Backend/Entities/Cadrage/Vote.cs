using Gprojet.Backend.Entities.Organisation;

namespace Gprojet.Backend.Entities.Cadrage;

/// <summary>Table cadrage.vote : vote d'un agent sur un post-it ou une idée (un seul par agent et par cible).</summary>
public class Vote : EntiteAuditable
{
    public Guid AgentId { get; set; }

    public Guid? PostItId { get; set; }

    public Guid? IdeeId { get; set; }

    public short Poids { get; set; } = 1;

    public Agent Agent { get; set; } = null!;

    public PostIt? PostIt { get; set; }

    public Idee? Idee { get; set; }
}
