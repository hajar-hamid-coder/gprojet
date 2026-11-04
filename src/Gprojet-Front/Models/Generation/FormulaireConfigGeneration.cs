using FluentValidation.Results;
using Gprojet.Backend.Contracts.Generation;

namespace Gprojet.Front.Models.Generation;

/// <summary>Saisie de la configuration de génération ; les règles sont celles, partagées, de <see cref="SaisieConfigGenerationDtoValidator"/>.</summary>
public sealed class FormulaireConfigGeneration
{
    private static readonly SaisieConfigGenerationDtoValidator Validateur = new();

    public StackBackDto StackBack { get; set; } = StackBackDto.Dotnet10;

    public StackFrontDto StackFront { get; set; } = StackFrontDto.BlazorWasm;

    public ArchitectureGenerationDto Architecture { get; set; } = ArchitectureGenerationDto.CouchesGp;

    public string DepotGitlabId { get; set; } = "";

    public string BrancheCible { get; set; } = "";

    public static FormulaireConfigGeneration Depuis(ConfigGenerationDto c) => new()
    {
        StackBack = c.StackBack, StackFront = c.StackFront, Architecture = c.Architecture, DepotGitlabId = c.DepotGitlabId ?? "", BrancheCible = c.BrancheCible,
    };

    public SaisieConfigGenerationDto VersDto(uint version = 0) =>
        new(StackBack, StackFront, Architecture, string.IsNullOrWhiteSpace(DepotGitlabId) ? null : DepotGitlabId.Trim(), BrancheCible.Trim(), version);

    public ValidationResult Valider() => Validateur.Validate(VersDto());
}
