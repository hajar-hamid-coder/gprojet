using FluentValidation.Results;
using Gprojet.Backend.Contracts.Exigences;

namespace Gprojet.Front.Models.Exigences;

/// <summary>Saisie d'une règle de gestion ; mêmes noms que <see cref="SaisieRegleGestionDto"/>.</summary>
public sealed class FormulaireRegleGestion
{
    private static readonly SaisieRegleGestionDtoValidator Validateur = new();

    public string Titre { get; set; } = "";

    public string Description { get; set; } = "";

    public static FormulaireRegleGestion De(RegleGestionDto r) => new() { Titre = r.Titre, Description = r.Description };

    public SaisieRegleGestionDto VersDto() => new(Titre.Trim(), Description.Trim());

    public ValidationResult Valider() => Validateur.Validate(VersDto());
}
