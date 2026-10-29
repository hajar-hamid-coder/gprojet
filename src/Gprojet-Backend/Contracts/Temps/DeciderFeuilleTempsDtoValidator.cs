using FluentValidation;

namespace Gprojet.Backend.Contracts.Temps;

public sealed class DeciderFeuilleTempsDtoValidator : AbstractValidator<DeciderFeuilleTempsDto>
{
    public DeciderFeuilleTempsDtoValidator()
    {
        RuleFor(x => x.Motif).NotEmpty().When(x => !x.Valider).WithMessage("Un rejet doit être motivé.");
        RuleFor(x => x.Motif).MaximumLength(2000);
    }
}
