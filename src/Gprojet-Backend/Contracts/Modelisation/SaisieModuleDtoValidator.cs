using FluentValidation;

namespace Gprojet.Backend.Contracts.Modelisation;

public sealed class SaisieModuleDtoValidator : AbstractValidator<SaisieModuleDto>
{
    public SaisieModuleDtoValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(50);
        RuleFor(x => x.Nom).NotEmpty().MaximumLength(150);
        RuleFor(x => x.SchemaBd).NomTechnique();
        RuleFor(x => x.Namespace).EspaceDeNoms();
        RuleFor(x => x.Ordre).GreaterThan((short)0);
    }
}
