using FluentValidation;

namespace Gprojet.Backend.Contracts.Projets;

public sealed class ModifierMembreDtoValidator : AbstractValidator<ModifierMembreDto>
{
    public ModifierMembreDtoValidator()
    {
        RuleFor(x => x.QuotaPct).InclusiveBetween(0m, 100m).PrecisionScale(5, 2, true);
        RuleFor(x => x.RoleProjet).Must(r => r != RoleDeProjet.ChefProjet).WithMessage("Désignez le chef de projet par la désignation dédiée.");
        RuleFor(x => x.DateFin).GreaterThanOrEqualTo(x => x.DateDebut!.Value).When(x => x.DateDebut is not null && x.DateFin is not null);
    }
}
