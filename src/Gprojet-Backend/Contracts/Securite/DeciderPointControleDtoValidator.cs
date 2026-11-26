using FluentValidation;

namespace Gprojet.Backend.Contracts.Securite;

public sealed class DeciderPointControleDtoValidator : AbstractValidator<DeciderPointControleDto>
{
    public DeciderPointControleDtoValidator()
    {
        RuleFor(x => x.Statut).IsInEnum();
        RuleFor(x => x.Commentaire).MaximumLength(LimitesSecurite.TexteMax);
        RuleFor(x => x.Commentaire).NotEmpty().When(x => x.Statut is StatutDePointControle.NonConforme or StatutDePointControle.NonApplicable)
            .WithMessage("Un commentaire est exigé pour un point non conforme ou non applicable.");
    }
}
