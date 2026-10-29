using FluentValidation;

namespace Gprojet.Backend.Contracts.Temps;

public sealed class ModifierCategorieActiviteDtoValidator : AbstractValidator<ModifierCategorieActiviteDto>
{
    public ModifierCategorieActiviteDtoValidator() => RuleFor(x => x.Libelle).NotEmpty().MaximumLength(100);
}
