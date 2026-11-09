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

    /// <summary>Identifiant du pipeline GitLab déclenché (texte).</summary>
    public string? PipelineId { get; set; }

    public string? PipelineUrl { get; set; }

    /// <summary>Numéros de ticket livrés, séparés par des virgules.</summary>
    public string? TicketsInclus { get; set; }

    /// <summary>Approbateur d'un déploiement PROD (jamais le demandeur).</summary>
    public Guid? ApprouveParId { get; set; }

    public DateTimeOffset? ApprouveLe { get; set; }

    /// <summary>Redéploiement d'une version précédente réussie.</summary>
    public bool EstRollback { get; set; }

    public Environnement Environnement { get; set; } = null!;

    public Agent? DeployePar { get; set; }

    public Agent? ApprouvePar { get; set; }
}
