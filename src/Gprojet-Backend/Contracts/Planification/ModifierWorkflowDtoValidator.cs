using FluentValidation;

namespace Gprojet.Backend.Contracts.Planification;

public sealed class ModifierWorkflowDtoValidator : AbstractValidator<ModifierWorkflowDto>
{
    public ModifierWorkflowDtoValidator() => RuleFor(x => x.Libelle).NotEmpty().MaximumLength(150);
}
