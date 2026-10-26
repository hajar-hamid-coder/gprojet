using FluentValidation;

namespace Gprojet.Backend.Contracts.Projets;

public sealed class AjouterMembreDtoValidator : AbstractValidator<AjouterMembreDto>
{
    public AjouterMembreDtoValidator()
    {
        RuleFor(x => x.AgentId).NotEmpty();
        RuleFor(x => x.RoleProjet).Must(r => r != RoleDeProjet.ChefProjet).WithMessage("Ajoutez l'agent comme membre puis désignez-le chef de projet.");
        RuleFor(x => x.QuotaPct).InclusiveBetween(0m, 100m).PrecisionScale(5, 2, true);
        RuleFor(x => x.DateFin).GreaterThanOrEqualTo(x => x.DateDebut!.Value).When(x => x.DateDebut is not null && x.DateFin is not null);
    }
}
