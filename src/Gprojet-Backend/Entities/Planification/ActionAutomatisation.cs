using Gprojet.Backend.Entities.Organisation;

namespace Gprojet.Backend.Entities.Planification;

/// <summary>Table planif.action_automatisation : action d'une règle, exécutée dans l'ordre ; seul le paramètre de son type est renseigné.</summary>
public class ActionAutomatisation : EntiteAuditable
{
    public Guid RegleId { get; set; }

    public short Ordre { get; set; }

    public TypeActionAutomatisation TypeAction { get; set; }

    public Guid? AgentId { get; set; }

    public Guid? StatutId { get; set; }

    public DestinataireAutomatisation? Destinataire { get; set; }

    public RegleAutomatisation Regle { get; set; } = null!;

    public Agent? Agent { get; set; }

    public StatutWorkflow? Statut { get; set; }
}
