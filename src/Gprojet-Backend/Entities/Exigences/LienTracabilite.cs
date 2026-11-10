using Gprojet.Backend.Entities.Conception;
using Gprojet.Backend.Entities.Modelisation;
using Gprojet.Backend.Entities.Planification;

namespace Gprojet.Backend.Entities.Exigences;

/// <summary>Table exigences.lien_tracabilite : lien de traçabilité d'une exigence vers une seule cible : écran, ticket, entité du modèle ou règle de gestion.</summary>
public class LienTracabilite : EntiteAuditable
{
    public Guid ExigenceId { get; set; }

    public Guid? EcranId { get; set; }

    public Guid? TicketId { get; set; }

    public Guid? EntiteId { get; set; }

    public Guid? RegleGestionId { get; set; }

    public Exigence Exigence { get; set; } = null!;

    public Ecran? Ecran { get; set; }

    public Ticket? Ticket { get; set; }

    public Entite? Entite { get; set; }

    public RegleGestion? RegleGestion { get; set; }
}
