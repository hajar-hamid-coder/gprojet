namespace Gprojet.Backend.Contracts.Deploiement;

/// <summary>Demande de déploiement : <see cref="Version"/> = nom d'un tag GitLab du dépôt du projet.</summary>
public sealed record DeclencherDeploiementDto(string Version, Guid EnvironnementId);
