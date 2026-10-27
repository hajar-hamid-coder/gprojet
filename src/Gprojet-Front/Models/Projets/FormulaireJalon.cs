using FluentValidation.Results;
using Gprojet.Backend.Contracts.Projets;

namespace Gprojet.Front.Models.Projets;

/// <summary>Saisie du dialogue de jalon ; les noms de propriétés sont ceux de <see cref="SaisieJalonDto"/>.</summary>
public sealed class FormulaireJalon
{
    private static readonly SaisieJalonDtoValidator Validateur = new();

    public string Libelle { get; set; } = "";

    public DateOnly? DatePrevue { get; set; }

    public Guid? PhaseId { get; set; }

    public DateOnly? DateReelle { get; set; }

    public bool Annule { get; set; }

    public static FormulaireJalon De(JalonDto j) => new()
    {
        Libelle = j.Libelle,
        DatePrevue = j.DatePrevue,
        PhaseId = j.PhaseId,
        DateReelle = j.DateReelle,
        Annule = j.Statut == StatutDeJalon.Annule,
    };

    public SaisieJalonDto VersDto() => new(Libelle.Trim(), DatePrevue ?? default, PhaseId, DateReelle, Annule);

    // La date prévue est obligatoire : le DTO ne la porte pas nullable, la règle est donc posée ici sur le champ.
    public ValidationResult Valider()
    {
        var r = Validateur.Validate(VersDto());
        if (DatePrevue is null)
        {
            r.Errors.Add(new ValidationFailure(nameof(DatePrevue), "La date prévue est obligatoire."));
        }

        return r;
    }
}
