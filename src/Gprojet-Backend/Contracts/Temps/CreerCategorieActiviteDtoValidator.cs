using FluentValidation;

namespace Gprojet.Backend.Contracts.Temps;

public sealed class CreerCategorieActiviteDtoValidator : AbstractValidator<CreerCategorieActiviteDto>
{
    public CreerCategorieActiviteDtoValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(30).Matches("^[A-Z0-9_]+$").WithMessage("Le code n'accepte que des majuscules, chiffres et _.");
        RuleFor(x => x.Libelle).NotEmpty().MaximumLength(100);
    }
}
