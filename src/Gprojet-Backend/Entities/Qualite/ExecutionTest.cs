using Gprojet.Backend.Entities.Organisation;
using Gprojet.Backend.Entities.Planification;

namespace Gprojet.Backend.Entities.Qualite;

/// <summary>Table qualite.execution_test : passage d'un cas de test dans une campagne (manuel ou importé d'un pipeline), plusieurs par cas (re-test) ; un échec peut ouvrir une anomalie de recette.</summary>
public class ExecutionTest : EntiteAuditable
{
    public Guid CampagneId { get; set; }

    public Guid CasTestId { get; set; }

    public StatutExecutionTest Statut { get; set; } = StatutExecutionTest.NonExecute;

    public SourceExecutionTest Source { get; set; } = SourceExecutionTest.Manuelle;

    public Guid? ExecuteurId { get; set; }

    public DateTimeOffset? ExecuteLe { get; set; }

    public int? DureeMs { get; set; }

    /// <summary>Rang (à partir de 1) de l'étape du cas en échec.</summary>
    public short? EtapeEnEchec { get; set; }

    public string? Commentaire { get; set; }

    public string? PipelineId { get; set; }

    public Guid? TicketId { get; set; }

    public CampagneTest Campagne { get; set; } = null!;

    public CasTest CasTest { get; set; } = null!;

    public Agent? Executeur { get; set; }

    public Ticket? Ticket { get; set; }
}
