using Gprojet.Backend.Entities.Organisation;

namespace Gprojet.Backend.Entities.Deploiement;

/// <summary>Table deploiement.execution_deploiement : une mise en ligne d'une version sur un environnement.</summary>
public class ExecutionDeploiement : EntiteAuditable
{
    public Guid EnvironnementId { get; set; }

    public string Version { get; set; } = null!;

    public StatutDeploiement Statut { get; set; } = StatutDeploiement.Planifie;

    public DateTimeOffset? DebutLe { get; set; }

    public DateTimeOffset? FinLe { get; set; }

    public Guid? DeployeParId { get; set; }

    public string? Commentaire { get; set; }

    public Environnement Environnement { get; set; } = null!;

    public Agent? DeployePar { get; set; }
}
