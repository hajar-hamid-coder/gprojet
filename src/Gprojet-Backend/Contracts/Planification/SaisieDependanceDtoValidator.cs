using FluentValidation;

namespace Gprojet.Backend.Contracts.Planification;

public sealed class SaisieDependanceDtoValidator : AbstractValidator<SaisieDependanceDto>
{
    private const decimal DelaiMax = 9999.99m;

    public SaisieDependanceDtoValidator()
    {
        RuleFor(x => x.PredecesseurId).NotEmpty();
        RuleFor(x => x.SuccesseurId).NotEmpty().NotEqual(x => x.PredecesseurId).WithMessage("Une tâche ne peut pas dépendre d'elle-même.");
        RuleFor(x => x.TypeLien).IsInEnum();
        RuleFor(x => x.DelaiJ).InclusiveBetween(-DelaiMax, DelaiMax);
    }
}
