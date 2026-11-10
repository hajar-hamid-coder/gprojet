using FluentValidation.Results;
using Gprojet.Backend.Contracts.Exigences;

namespace Gprojet.Front.Models.Exigences;

/// <summary>Saisie du dialogue de user story ; les noms de propriétés sont ceux de <see cref="SaisieUserStoryDto"/>.</summary>
public sealed class FormulaireUserStory
{
    private static readonly SaisieUserStoryDtoValidator Validateur = new();

    public string EnTantQue { get; set; } = "";

    public string JeVeux { get; set; } = "";

    public string? AfinDe { get; set; }

    public Guid? ExigenceId { get; set; }

    public PrioriteDeExigence Priorite { get; set; } = PrioriteDeExigence.Should;

    public StatutDeUserStory Statut { get; set; } = StatutDeUserStory.Brouillon;

    public static FormulaireUserStory De(UserStoryDto s) => new() { EnTantQue = s.EnTantQue, JeVeux = s.JeVeux, AfinDe = s.AfinDe, ExigenceId = s.ExigenceId, Priorite = s.Priorite, Statut = s.Statut };

    public SaisieUserStoryDto VersDto() => new(EnTantQue.Trim(), JeVeux.Trim(), SaisieTexte.Vide(AfinDe), ExigenceId, Priorite, Statut);

    public ValidationResult Valider() => Validateur.Validate(VersDto());
}
