using FluentValidation;

namespace Gprojet.Backend.Contracts.Commun;

public sealed class SaisieJetonDtoValidator : AbstractValidator<SaisieJetonDto>
{
    public SaisieJetonDtoValidator()
    {
        RuleFor(x => x.Nom).NotEmpty().MaximumLength(LimitesApiPublique.NomMax);
        RuleFor(x => x.Portee).IsInEnum();
        RuleFor(x => x.JoursValidite).InclusiveBetween(1, LimitesApiPublique.JoursValiditeMax);
    }
}
