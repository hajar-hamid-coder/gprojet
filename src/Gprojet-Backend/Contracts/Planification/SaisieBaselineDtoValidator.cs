using FluentValidation;

namespace Gprojet.Backend.Contracts.Planification;

public sealed class SaisieBaselineDtoValidator : AbstractValidator<SaisieBaselineDto>
{
    public SaisieBaselineDtoValidator()
    {
        RuleFor(x => x.Libelle).NotEmpty().MaximumLength(150);
    }
}
