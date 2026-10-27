using FluentValidation;

namespace Gprojet.Backend.Contracts.Planification;

public sealed class CreerWorkflowDtoValidator : AbstractValidator<CreerWorkflowDto>
{
    public CreerWorkflowDtoValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(30).Matches("^[A-Z0-9_]+$").WithMessage("Le code n'accepte que des majuscules, chiffres et _.");
        RuleFor(x => x.Libelle).NotEmpty().MaximumLength(150);
        RuleFor(x => x.TypeElement).IsInEnum();
    }
}
