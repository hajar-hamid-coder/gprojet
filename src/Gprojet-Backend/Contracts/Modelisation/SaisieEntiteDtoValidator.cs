using FluentValidation;

namespace Gprojet.Backend.Contracts.Modelisation;

public sealed class SaisieEntiteDtoValidator : AbstractValidator<SaisieEntiteDto>
{
    public SaisieEntiteDtoValidator()
    {
        RuleFor(x => x.ModuleId).NotEmpty();
        RuleFor(x => x.Nom).NotEmpty().MaximumLength(100);
        RuleFor(x => x.NomTechnique).NomTechnique();
        RuleFor(x => x.NomPluriel).NotEmpty().MaximumLength(100);
        RuleFor(x => x.LibelleUi).MaximumLength(150);
        RuleFor(x => x.Stereotype).IsInEnum();
        RuleFor(x => x.StrategieHeritage).IsInEnum();
    }
}
