using FluentValidation;

namespace Gprojet.Backend.Contracts.Temps;

public sealed class DemandePlanChargeDtoValidator : AbstractValidator<DemandePlanChargeDto>
{
    public DemandePlanChargeDtoValidator()
    {
        RuleFor(x => x.Debut).NotEqual(default(DateOnly));
        RuleFor(x => x.Fin).GreaterThanOrEqualTo(x => x.Debut).WithMessage("La fin de période doit suivre son début.");
        RuleFor(x => x.Fin).Must((x, fin) => fin.DayNumber - x.Debut.DayNumber <= 366).WithMessage("La période ne peut dépasser un an.");
        RuleFor(x => x.Niveau).IsInEnum();
    }
}
