using Gprojet.Backend.Entities.Organisation;

namespace Gprojet.Backend.Entities.Planification;

/// <summary>Table planif.vote_poker : vote d'un agent sur un ticket de sprint.</summary>
public class VotePoker : EntiteAuditable
{
    public Guid SprintTicketId { get; set; }

    public Guid AgentId { get; set; }

    public decimal Valeur { get; set; }

    public SprintTicket SprintTicket { get; set; } = null!;

    public Agent Agent { get; set; } = null!;
}
