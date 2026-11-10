using FluentValidation.Results;
using Gprojet.Backend.Contracts.Exigences;

namespace Gprojet.Front.Models.Exigences;

/// <summary>Saisie d'un critère d'acceptation Gherkin (Étant donné / Quand / Alors) ; mêmes noms que <see cref="SaisieCritereAcceptationDto"/>.</summary>
public sealed class FormulaireCritere
{
    private static readonly SaisieCritereAcceptationDtoValidator Validateur = new();

    public string EtantDonne { get; set; } = "";

    public string Quand { get; set; } = "";

    public string Alors { get; set; } = "";

    public static FormulaireCritere De(CritereAcceptationDto c) => new() { EtantDonne = c.EtantDonne, Quand = c.Quand, Alors = c.Alors };

    public SaisieCritereAcceptationDto VersDto() => new(EtantDonne.Trim(), Quand.Trim(), Alors.Trim());

    public ValidationResult Valider() => Validateur.Validate(VersDto());
}
