using FluentValidation;

namespace Gprojet.Backend.Contracts.Planification;

public sealed class DeciderValidationPhaseDtoValidator : AbstractValidator<DeciderValidationPhaseDto>
{
    public DeciderValidationPhaseDtoValidator()
    {
        RuleFor(x => x.Commentaire).NotEmpty().When(x => !x.Approuver).WithMessage("Un rejet doit être motivé.");
        RuleFor(x => x.Commentaire).MaximumLength(2000);
    }
}
