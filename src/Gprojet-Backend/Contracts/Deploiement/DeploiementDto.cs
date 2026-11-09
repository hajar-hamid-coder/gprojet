namespace Gprojet.Backend.Contracts.Deploiement;

/// <summary>Une exécution de déploiement : qui, quand, quelle version, sur quel environnement, avec quels tickets. <see cref="Commentaire"/> porte le message d'échec éventuel.</summary>
public sealed record DeploiementDto(
    Guid Id,
    Guid EnvironnementId,
    string EnvironnementNom,
    TypeDeEnvironnement TypeEnvironnement,
    string Version,
    StatutDuDeploiement Statut,
    DateTimeOffset? DebutLe,
    DateTimeOffset? FinLe,
    Guid? DeployeParId,
    string? Commentaire,
    string? PipelineUrl,
    string[] TicketsInclus,
    bool EstRollback,
    Guid? ApprouveParId,
    DateTimeOffset? ApprouveLe,
    string? DeployeParLibelle = null);
