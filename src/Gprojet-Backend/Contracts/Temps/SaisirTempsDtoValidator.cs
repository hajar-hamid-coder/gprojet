using FluentValidation;

namespace Gprojet.Backend.Contracts.Temps;

public sealed class SaisirTempsDtoValidator : AbstractValidator<SaisirTempsDto>
{
    public SaisirTempsDtoValidator()
    {
        RuleFor(x => x.DateSaisie).NotEqual(default(DateOnly));
        RuleFor(x => x.DureeH).GreaterThan(0).LessThanOrEqualTo(24).PrecisionScale(5, 2, false);
        RuleFor(x => x.CategorieId).NotEmpty();
        RuleFor(x => x.Commentaire).MaximumLength(500);
    }
}
