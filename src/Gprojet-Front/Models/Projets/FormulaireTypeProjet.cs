using FluentValidation.Results;
using Gprojet.Backend.Contracts.Projets;

namespace Gprojet.Front.Models.Projets;

/// <summary>Saisie d'un type de projet ; le code n'est éditable qu'à la création.</summary>
public sealed class FormulaireTypeProjet
{
    public string Code { get; set; } = "";

    public string Libelle { get; set; } = "";

    public string? Description { get; set; }

    public bool Actif { get; set; } = true;

    public static FormulaireTypeProjet Depuis(TypeProjetDto t) =>
        new() { Code = t.Code, Libelle = t.Libelle, Description = t.Description, Actif = t.Actif };

    public CreerTypeProjetDto VersCreation() => new(Code.Trim().ToUpperInvariant(), Libelle.Trim(), Vide(Description));

    public ModifierTypeProjetDto VersModification(uint version) => new(Libelle.Trim(), Vide(Description), Actif, version);

    public ValidationResult Valider(bool creation) =>
        creation ? new CreerTypeProjetDtoValidator().Validate(VersCreation()) : new ModifierTypeProjetDtoValidator().Validate(VersModification(0));

    private static string? Vide(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
}
