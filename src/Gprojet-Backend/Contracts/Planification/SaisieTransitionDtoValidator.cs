using FluentValidation;

namespace Gprojet.Backend.Contracts.Planification;

public sealed class SaisieTransitionDtoValidator : AbstractValidator<SaisieTransitionDto>
{
    private static readonly string[] Roles = ["CHEF_PROJET", "MEMBRE", "OBSERVATEUR"];

    public SaisieTransitionDtoValidator()
    {
        RuleFor(x => x.StatutDepuisId).NotEmpty();
        RuleFor(x => x.StatutVersId).NotEmpty().NotEqual(x => x.StatutDepuisId).WithMessage("Une transition relie deux statuts différents.");
        RuleFor(x => x.Libelle).MaximumLength(100);
        RuleFor(x => x.RolesAutorises).NotNull();
        RuleForEach(x => x.RolesAutorises).Must(Roles.Contains).WithMessage("Rôle inconnu (CHEF_PROJET, MEMBRE ou OBSERVATEUR).");
    }
}
