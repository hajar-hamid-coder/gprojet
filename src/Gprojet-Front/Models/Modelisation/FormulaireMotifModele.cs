using FluentValidation.Results;
using Gprojet.Backend.Contracts.Modelisation;

namespace Gprojet.Front.Models.Modelisation;

/// <summary>Saisie du motif d'un retour en brouillon : obligatoire (règle partagée <see cref="TransitionModeleDtoValidator"/>).</summary>
public sealed class FormulaireMotifModele
{
    private static readonly TransitionModeleDtoValidator Validateur = new();

    public string Motif { get; set; } = "";

    public ValidationResult Valider() => Validateur.Validate(new TransitionModeleDto(StatutModeleDto.Brouillon, Motif.Trim()));
}
