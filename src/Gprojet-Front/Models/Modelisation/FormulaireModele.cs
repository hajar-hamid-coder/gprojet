using FluentValidation.Results;
using Gprojet.Backend.Contracts.Modelisation;

namespace Gprojet.Front.Models.Modelisation;

/// <summary>Saisie d'un nouveau modèle de domaine ; les noms de propriétés sont ceux de <see cref="SaisieModeleDto"/>.</summary>
public sealed class FormulaireModele
{
    private static readonly SaisieModeleDtoValidator Validateur = new();

    public string Nom { get; set; } = "";

    public string NamespaceRacine { get; set; } = "";

    public SaisieModeleDto VersDto() => new(Nom.Trim(), NamespaceRacine.Trim());

    public ValidationResult Valider() => Validateur.Validate(VersDto());
}
