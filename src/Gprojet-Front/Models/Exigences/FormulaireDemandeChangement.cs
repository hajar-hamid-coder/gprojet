using FluentValidation.Results;
using Gprojet.Backend.Contracts.Exigences;

namespace Gprojet.Front.Models.Exigences;

/// <summary>Saisie d'une demande de changement ; mêmes noms que <see cref="SaisieDemandeChangementDto"/>.</summary>
public sealed class FormulaireDemandeChangement
{
    private static readonly SaisieDemandeChangementDtoValidator Validateur = new();

    public string Titre { get; set; } = "";

    public string Description { get; set; } = "";

    public Guid? ExigenceId { get; set; }

    public string? TitrePropose { get; set; }

    public string? DescriptionProposee { get; set; }

    public SaisieDemandeChangementDto VersDto() =>
        new(Titre.Trim(), Description.Trim(), ExigenceId, SaisieTexte.Vide(TitrePropose), SaisieTexte.Vide(DescriptionProposee));

    public ValidationResult Valider() => Validateur.Validate(VersDto());
}
