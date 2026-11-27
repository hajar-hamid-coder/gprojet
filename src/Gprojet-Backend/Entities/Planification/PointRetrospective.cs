using Gprojet.Backend.Entities.Organisation;

namespace Gprojet.Backend.Entities.Planification;

/// <summary>Table planif.point_retrospective : point de rétrospective ; une ACTION peut devenir un ticket.</summary>
public class PointRetrospective : EntiteAuditable
{
    public Guid SprintId { get; set; }

    public TypePointRetrospective TypePoint { get; set; }

    public string Texte { get; set; } = null!;

    public Guid? AuteurId { get; set; }

    public Guid? TicketId { get; set; }

    public Sprint Sprint { get; set; } = null!;

    public Agent? Auteur { get; set; }

    public Ticket? Ticket { get; set; }
}
