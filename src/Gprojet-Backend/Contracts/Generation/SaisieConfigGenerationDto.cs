namespace Gprojet.Backend.Contracts.Generation;

/// <summary>Enregistrement de la configuration (création si le projet n'en a pas, sinon <see cref="Version"/> exigée).</summary>
public sealed record SaisieConfigGenerationDto(
    StackBackDto StackBack,
    StackFrontDto StackFront,
    ArchitectureGenerationDto Architecture,
    string? DepotGitlabId,
    string BrancheCible,
    uint Version = 0);
