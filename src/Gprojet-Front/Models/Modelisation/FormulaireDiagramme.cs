using FluentValidation.Results;
using Gprojet.Backend.Contracts.Modelisation;

namespace Gprojet.Front.Models.Modelisation;

/// <summary>Saisie d'un nouveau diagramme (MCD ou classes) ; les noms de propriétés sont ceux de <see cref="SaisieDiagrammeDto"/>.</summary>
public sealed class FormulaireDiagramme
{
    private static readonly SaisieDiagrammeDtoValidator Validateur = new();

    public TypeDiagrammeDto Type { get; set; } = TypeDiagrammeDto.Mcd;

    public string Nom { get; set; } = "";

    public SaisieDiagrammeDto VersDto() => new(Type, Nom.Trim());

    public ValidationResult Valider() => Validateur.Validate(VersDto());
}
