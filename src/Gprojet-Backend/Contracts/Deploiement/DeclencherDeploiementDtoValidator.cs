using FluentValidation;

namespace Gprojet.Backend.Contracts.Deploiement;

public sealed class DeclencherDeploiementDtoValidator : AbstractValidator<DeclencherDeploiementDto>
{
    public DeclencherDeploiementDtoValidator()
    {
        RuleFor(x => x.Version).NotEmpty().MaximumLength(100);
        RuleFor(x => x.EnvironnementId).NotEmpty();
    }
}
