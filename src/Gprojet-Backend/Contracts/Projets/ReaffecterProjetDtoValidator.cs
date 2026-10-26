using FluentValidation;

namespace Gprojet.Backend.Contracts.Projets;

public sealed class ReaffecterProjetDtoValidator : AbstractValidator<ReaffecterProjetDto>
{
    public ReaffecterProjetDtoValidator()
    {
        RuleFor(x => x.EntiteCibleId).NotEmpty();
        RuleFor(x => x.Motif).Must(m => !string.IsNullOrWhiteSpace(m)).WithMessage("Le motif de la réaffectation est obligatoire.");
        RuleFor(x => x.ChargePrevueJh).InclusiveBetween(0m, 99_999_999.99m).PrecisionScale(10, 2, true).When(x => x.ChargePrevueJh is not null);
    }
}
