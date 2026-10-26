using FluentValidation;

namespace Gprojet.Backend.Contracts.Projets;

public sealed class ModifierTypeProjetDtoValidator : AbstractValidator<ModifierTypeProjetDto>
{
    public ModifierTypeProjetDtoValidator() => RuleFor(x => x.Libelle).NotEmpty().MaximumLength(150);
}
