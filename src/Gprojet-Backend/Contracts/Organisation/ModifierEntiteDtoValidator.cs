using FluentValidation;

namespace Gprojet.Backend.Contracts.Organisation;

public sealed class ModifierEntiteDtoValidator : AbstractValidator<ModifierEntiteDto>
{
    public ModifierEntiteDtoValidator()
    {
        RuleFor(x => x.Libelle).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Sigle).MaximumLength(30);
    }
}
