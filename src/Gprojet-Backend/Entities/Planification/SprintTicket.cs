namespace Gprojet.Backend.Entities.Planification;

/// <summary>Table planif.sprint_ticket : ticket embarqué dans un sprint, avec son estimation en points.</summary>
public class SprintTicket : EntiteAuditable
{
    public Guid SprintId { get; set; }

    public Guid TicketId { get; set; }

    public decimal? Points { get; set; }

    public bool PokerRevele { get; set; }

    public DateOnly AjouteLe { get; set; }

    public Sprint Sprint { get; set; } = null!;

    public Ticket Ticket { get; set; } = null!;
}
