using FluentValidation;

namespace Gprojet.Backend.Contracts.Deploiement;

public sealed class RefuserDeploiementDtoValidator : AbstractValidator<RefuserDeploiementDto>
{
    public RefuserDeploiementDtoValidator() => RuleFor(x => x.Motif).MaximumLength(500);
}
