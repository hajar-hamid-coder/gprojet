using FluentValidation;

namespace Gprojet.Backend.Contracts.Modelisation;

public sealed class SaisieParametreMethodeDtoValidator : AbstractValidator<SaisieParametreMethodeDto>
{
    public SaisieParametreMethodeDtoValidator()
    {
        RuleFor(x => x.Nom).Identifiant();
        RuleFor(x => x.Type).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Ordre).GreaterThan((short)0);
        RuleFor(x => x.ValeurDefaut).MaximumLength(200);
        RuleFor(x => x.ValeurDefaut).Null().When(x => !x.EstOptionnel).WithMessage("Une valeur par défaut suppose un paramètre optionnel.");
    }
}
