using FluentValidation;

namespace Gprojet.Backend.Contracts.Planification;

public sealed class SaisieStatutDtoValidator : AbstractValidator<SaisieStatutDto>
{
    public SaisieStatutDtoValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(30).Matches("^[A-Z0-9_]+$").WithMessage("Le code n'accepte que des majuscules, chiffres et _.");
        RuleFor(x => x.Libelle).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Categorie).IsInEnum();
        RuleFor(x => x.Couleur).Matches("^#[0-9A-Fa-f]{6}$").When(x => x.Couleur is not null);
        RuleFor(x => x.Ordre).GreaterThanOrEqualTo((short)0);
    }
}
