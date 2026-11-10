using FluentValidation;

namespace Gprojet.Backend.Contracts.Exigences;

public sealed class AnalyseDemandeChangementDtoValidator : AbstractValidator<AnalyseDemandeChangementDto>
{
    public AnalyseDemandeChangementDtoValidator()
    {
        RuleFor(x => x.AnalyseImpact).NotEmpty().MaximumLength(LimitesExigences.TexteMax);
        RuleFor(x => x.ImpactChargeJh).InclusiveBetween(0m, LimitesExigences.ImpactMaxJh).PrecisionScale(8, 2, false);
    }
}
