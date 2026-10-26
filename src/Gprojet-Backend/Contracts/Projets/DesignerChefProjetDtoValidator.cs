using FluentValidation;

namespace Gprojet.Backend.Contracts.Projets;

public sealed class DesignerChefProjetDtoValidator : AbstractValidator<DesignerChefProjetDto>
{
    public DesignerChefProjetDtoValidator() => RuleFor(x => x.AgentId).NotEmpty();
}
