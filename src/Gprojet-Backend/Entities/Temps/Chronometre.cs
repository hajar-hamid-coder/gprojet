using Gprojet.Backend.Entities.Organisation;
using Gprojet.Backend.Entities.Planification;
using Gprojet.Backend.Entities.Projets;

namespace Gprojet.Backend.Entities.Temps;

/// <summary>Table temps.chronometre (H-116) : chronomètre en cours d'un agent, au plus un.</summary>
public class Chronometre : EntiteAuditable
{
    public Guid AgentId { get; set; }

    public Guid TicketId { get; set; }

    public Guid TacheId { get; set; }

    public Guid ProjetId { get; set; }

    public Guid CategorieId { get; set; }

    public DateTimeOffset Debut { get; set; }

    public Agent Agent { get; set; } = null!;

    public Ticket Ticket { get; set; } = null!;

    public Tache Tache { get; set; } = null!;

    public Projet Projet { get; set; } = null!;

    public CategorieActivite Categorie { get; set; } = null!;
}
