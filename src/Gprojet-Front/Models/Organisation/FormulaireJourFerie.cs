using FluentValidation.Results;
using Gprojet.Backend.Contracts.Organisation;

namespace Gprojet.Front.Models.Organisation;

public sealed class FormulaireJourFerie(int annee)
{
    public DateOnly DateFerie { get; set; } = new(annee, 1, 1);

    public string Libelle { get; set; } = "";

    public DefinirJourFerieDto VersDto() => new(DateFerie, Libelle.Trim());

    public ValidationResult Valider() => new DefinirJourFerieDtoValidator().Validate(VersDto());
}
