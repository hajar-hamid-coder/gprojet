using FluentValidation.Results;
using Gprojet.Backend.Contracts.Projets;

namespace Gprojet.Front.Models.Projets;

/// <summary>Saisie du dialogue Renvoyer : le motif est obligatoire (règle partagée <see cref="RenvoyerAffectationDtoValidator"/>).</summary>
public sealed class FormulaireRenvoi
{
    private static readonly RenvoyerAffectationDtoValidator Validateur = new();

    public string Motif { get; set; } = "";

    public ValidationResult Valider() => Validateur.Validate(new RenvoyerAffectationDto(Motif.Trim()));
}
