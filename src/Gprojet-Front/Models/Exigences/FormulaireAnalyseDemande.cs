using FluentValidation.Results;
using Gprojet.Backend.Contracts.Exigences;

namespace Gprojet.Front.Models.Exigences;

/// <summary>Analyse d'impact d'une demande (texte et charge en jours-homme) ; mêmes noms que <see cref="AnalyseDemandeChangementDto"/>.</summary>
public sealed class FormulaireAnalyseDemande
{
    private static readonly AnalyseDemandeChangementDtoValidator Validateur = new();

    public string AnalyseImpact { get; set; } = "";

    public decimal ImpactChargeJh { get; set; }

    public static FormulaireAnalyseDemande De(DemandeChangementDto d) => new() { AnalyseImpact = d.AnalyseImpact ?? "", ImpactChargeJh = d.ImpactChargeJh ?? 0m };

    public AnalyseDemandeChangementDto VersDto() => new(AnalyseImpact.Trim(), ImpactChargeJh);

    public ValidationResult Valider() => Validateur.Validate(VersDto());
}
