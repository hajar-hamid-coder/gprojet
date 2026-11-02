using FluentValidation.Results;
using Gprojet.Backend.Contracts.Modelisation;

namespace Gprojet.Front.Models.Modelisation;

/// <summary>Saisie du dialogue « nouvelle entité » de l'éditeur ; les noms de propriétés sont ceux de <see cref="SaisieEntiteDto"/>.</summary>
public sealed class FormulaireEntiteDiagramme
{
    private static readonly SaisieEntiteDtoValidator Validateur = new();

    public Guid ModuleId { get; set; }

    public string Nom { get; set; } = "";

    public string NomTechnique { get; set; } = "";

    public string NomPluriel { get; set; } = "";

    public SaisieEntiteDto VersDto() => new(ModuleId, Nom.Trim(), NomTechnique.Trim(), NomPluriel.Trim());

    public ValidationResult Valider() => Validateur.Validate(VersDto());
}
