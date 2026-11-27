namespace Gprojet.Backend.Entities.Planification;

/// <summary>Table planif.execution_automatisation : journal d'exécution des règles.</summary>
public class ExecutionAutomatisation : EntiteAuditable
{
    public Guid RegleId { get; set; }

    public Guid ProjetId { get; set; }

    public Guid TicketId { get; set; }

    public DateTimeOffset DateExecution { get; set; }

    public short Profondeur { get; set; }

    public ResultatAutomatisation Resultat { get; set; }

    public string? Detail { get; set; }

    public RegleAutomatisation Regle { get; set; } = null!;
}
