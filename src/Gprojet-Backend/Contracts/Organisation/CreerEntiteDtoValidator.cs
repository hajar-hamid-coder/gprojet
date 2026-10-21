using FluentValidation;

namespace Gprojet.Backend.Contracts.Organisation;

public sealed class CreerEntiteDtoValidator : AbstractValidator<CreerEntiteDto>
{
    public CreerEntiteDtoValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(30).Matches("^[A-Za-z0-9_-]+$").WithMessage("Le code ne contient que des lettres, chiffres, '-' et '_'.");
        RuleFor(x => x.Libelle).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Sigle).MaximumLength(30);
        RuleFor(x => x.Niveau).IsInEnum();
        RuleFor(x => x.ParentId).NotNull().When(x => x.Niveau != NiveauOrganigramme.Direction).WithMessage("Une division ou un service exige un parent.");
        RuleFor(x => x.ParentId).Null().When(x => x.Niveau == NiveauOrganigramme.Direction).WithMessage("Une direction n'a pas de parent.");
    }
}
