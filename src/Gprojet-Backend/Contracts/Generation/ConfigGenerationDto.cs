namespace Gprojet.Backend.Contracts.Generation;

/// <summary>
/// Configuration de génération d'un projet. <see cref="Id"/> est nul tant que le projet n'en a pas enregistré (valeurs par défaut) ;
/// <see cref="DepotGitlabId"/> est une référence informative (chemin ou identifiant du dépôt), jamais un jeton ; <see cref="Version"/> = jeton de concurrence.
/// </summary>
public sealed record ConfigGenerationDto(
    Guid? Id,
    Guid ProjetId,
    StackBackDto StackBack,
    StackFrontDto StackFront,
    ArchitectureGenerationDto Architecture,
    string? DepotGitlabId,
    string BrancheCible,
    uint Version);
