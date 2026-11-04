using FluentValidation.Results;
using Gprojet.Backend.Contracts.Generation;

namespace Gprojet.Front.Models.Generation;

/// <summary>Édition d'un template : chemin de sortie et contenu Scriban ; <see cref="Version"/> est le jeton de la surcharge éditée (0 tant qu'il n'y en a pas).</summary>
public sealed class FormulaireTemplate
{
    private static readonly SaisieTemplateGenerationDtoValidator Validateur = new();

    public string CheminSortie { get; set; } = "";

    public string Contenu { get; set; } = "";

    public uint Version { get; set; }

    public static FormulaireTemplate Depuis(TemplateGenerationDto t) => new() { CheminSortie = t.CheminSortie, Contenu = t.Contenu, Version = t.Version };

    public SaisieTemplateGenerationDto VersDto() => new(CheminSortie.Trim(), Contenu, Version);

    public ValidationResult Valider() => Validateur.Validate(VersDto());
}
