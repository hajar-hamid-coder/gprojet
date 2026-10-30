using FluentValidation;

namespace Gprojet.Backend.Contracts.Modelisation;

public sealed class SaisieValeurEnumerationDtoValidator : AbstractValidator<SaisieValeurEnumerationDto>
{
    public SaisieValeurEnumerationDtoValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(50);
        RuleFor(x => x.Libelle).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Ordre).GreaterThan((short)0);
    }
}
