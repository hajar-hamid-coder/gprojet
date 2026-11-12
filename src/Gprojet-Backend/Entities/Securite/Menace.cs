using Gprojet.Backend.Entities.Modelisation;
using Gprojet.Backend.Entities.Planification;
using Gprojet.Backend.Entities.Projets;

namespace Gprojet.Backend.Entities.Securite;

/// <summary>Table securite.menace : menace STRIDE sur un élément d'un diagramme d'architecture (probabilité × impact, contre-mesure), numérotée par projet (MEN-001).</summary>
public class Menace : EntiteAuditable
{
    public Guid ProjetId { get; set; }

    public int Numero { get; set; }

    public string Titre { get; set; } = null!;

    public string? Description { get; set; }

    public CategorieStride CategorieStride { get; set; }

    public string? ElementCible { get; set; }

    public Guid? DiagrammeId { get; set; }

    public short? Probabilite { get; set; }

    public short? Impact { get; set; }

    public string? ContreMesure { get; set; }

    public StatutMenace Statut { get; set; } = StatutMenace.Identifiee;

    public Guid? TicketId { get; set; }

    public Projet Projet { get; set; } = null!;

    public Diagramme? Diagramme { get; set; }

    public Ticket? Ticket { get; set; }
}
