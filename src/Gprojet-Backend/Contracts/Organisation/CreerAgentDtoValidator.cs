using FluentValidation;

namespace Gprojet.Backend.Contracts.Organisation;

public sealed class CreerAgentDtoValidator : AbstractValidator<CreerAgentDto>
{
    public CreerAgentDtoValidator()
    {
        RuleFor(x => x.Matricule).NotEmpty().MaximumLength(30).Matches("^[A-Za-z0-9_-]+$").WithMessage("Le matricule ne contient que des lettres, chiffres, '-' et '_'.");
        RuleFor(x => x.Nom).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Prenom).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Email).NotEmpty().MaximumLength(254).EmailAddress();
        RuleFor(x => x.Telephone).MaximumLength(30);
        RuleFor(x => x.EntiteId).NotEmpty();
        RuleFor(x => x.FonctionId).NotEqual(Guid.Empty);
        RuleFor(x => x.CapaciteHebdoH).InclusiveBetween(0m, 80m);
    }
}
