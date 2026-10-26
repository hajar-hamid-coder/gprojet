using FluentValidation;

namespace Gprojet.Backend.Contracts.Projets;

public sealed class AffecterProjetDtoValidator : AbstractValidator<AffecterProjetDto>
{
    public AffecterProjetDtoValidator()
    {
        RuleFor(x => x.EntiteCibleId).NotEmpty();
        RuleFor(x => x.ChargePrevueJh).InclusiveBetween(0m, 99_999_999.99m).PrecisionScale(10, 2, true).When(x => x.ChargePrevueJh is not null);
    }
}
