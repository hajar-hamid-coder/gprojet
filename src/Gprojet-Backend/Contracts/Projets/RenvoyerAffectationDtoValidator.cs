using FluentValidation;

namespace Gprojet.Backend.Contracts.Projets;

public sealed class RenvoyerAffectationDtoValidator : AbstractValidator<RenvoyerAffectationDto>
{
    public RenvoyerAffectationDtoValidator()
    {
        RuleFor(x => x.Motif).Must(m => !string.IsNullOrWhiteSpace(m)).WithMessage("Le motif du renvoi est obligatoire.");
    }
}
