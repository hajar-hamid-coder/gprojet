using FluentValidation;

namespace Gprojet.Backend.Contracts.Modelisation;

public sealed class TransitionModeleDtoValidator : AbstractValidator<TransitionModeleDto>
{
    public const int MotifMax = 1000;

    public TransitionModeleDtoValidator()
    {
        RuleFor(x => x.Cible).IsInEnum();
        RuleFor(x => x.Motif).MaximumLength(MotifMax);
        RuleFor(x => x.Motif).NotEmpty().WithMessage("Le retour en brouillon doit être motivé.").When(x => x.Cible == StatutModeleDto.Brouillon);
    }
}
