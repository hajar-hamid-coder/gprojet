using FluentValidation;

namespace Gprojet.Backend.Contracts.Modelisation;

public sealed class SaisiePatteDtoValidator : AbstractValidator<SaisiePatteDto>
{
    public SaisiePatteDtoValidator()
    {
        RuleFor(x => x.EntiteId).NotEmpty();
        RuleFor(x => x.CardMin).InclusiveBetween((short)0, (short)1);
        RuleFor(x => x.CardMax).IsInEnum();
        RuleFor(x => x.Role).NomTechniqueOptionnel();
        RuleFor(x => x.NomNavigation).MaximumLength(100);
        RuleFor(x => x.Ordre).GreaterThan((short)0);
    }
}
