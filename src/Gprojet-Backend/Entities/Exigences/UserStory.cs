using Gprojet.Backend.Entities.Planification;
using Gprojet.Backend.Entities.Projets;

namespace Gprojet.Backend.Entities.Exigences;

/// <summary>Table exigences.user_story : user story (En tant que / Je veux / Afin de), numérotée par projet (US-001).</summary>
public class UserStory : EntiteAuditable
{
    public Guid ProjetId { get; set; }

    public int Numero { get; set; }

    public Guid? ExigenceId { get; set; }

    public string EnTantQue { get; set; } = null!;

    public string JeVeux { get; set; } = null!;

    public string? AfinDe { get; set; }

    public PrioriteExigence Priorite { get; set; } = PrioriteExigence.Should;

    public StatutUserStory Statut { get; set; } = StatutUserStory.Brouillon;

    public Guid? TicketId { get; set; }

    public Projet Projet { get; set; } = null!;

    public Exigence? Exigence { get; set; }

    public Ticket? Ticket { get; set; }
}
