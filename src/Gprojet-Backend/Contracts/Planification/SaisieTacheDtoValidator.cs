using FluentValidation;

namespace Gprojet.Backend.Contracts.Planification;

public sealed class SaisieTacheDtoValidator : AbstractValidator<SaisieTacheDto>
{
    private const decimal ChargeMax = 999999.99m;

    public SaisieTacheDtoValidator()
    {
        RuleFor(x => x.Titre).NotEmpty().MaximumLength(250);
        RuleFor(x => x.Ordre).GreaterThan((short)0);
        RuleFor(x => x.ChargeOptimisteH).InclusiveBetween(0m, ChargeMax);
        RuleFor(x => x.ChargeProbableH).InclusiveBetween(0m, ChargeMax);
        RuleFor(x => x.ChargePessimisteH).InclusiveBetween(0m, ChargeMax);
        RuleFor(x => x.ChargeEstimeeH).InclusiveBetween(0m, ChargeMax);
        RuleFor(x => x).Must(x => new[] { x.ChargeOptimisteH, x.ChargeProbableH, x.ChargePessimisteH }.Count(c => c is null) is 0 or 3)
            .WithMessage("L'estimation à trois points exige les valeurs optimiste, probable et pessimiste.");
        RuleFor(x => x).Must(x => x.ChargeOptimisteH <= x.ChargeProbableH && x.ChargeProbableH <= x.ChargePessimisteH)
            .When(x => x.ChargeOptimisteH is not null && x.ChargeProbableH is not null && x.ChargePessimisteH is not null)
            .WithMessage("Il faut optimiste ≤ probable ≤ pessimiste.");
        RuleFor(x => x.RegleRecurrence).MaximumLength(100);
        RuleFor(x => x.RegleRecurrence).NotEmpty().When(x => x.EstRecurrente)
            .WithMessage("Une tâche récurrente exige sa règle de récurrence.");
        RuleFor(x => x.DateFinPrevue).GreaterThanOrEqualTo(x => x.DateDebutPrevue)
            .When(x => x.DateDebutPrevue is not null && x.DateFinPrevue is not null);
    }
}
