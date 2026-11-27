using FluentValidation;

namespace Gprojet.Backend.Contracts.Planification;

public sealed class SaisieSprintDtoValidator : AbstractValidator<SaisieSprintDto>
{
    public SaisieSprintDtoValidator()
    {
        RuleFor(x => x.PhaseId).NotEmpty();
        RuleFor(x => x.Nom).NotEmpty().MaximumLength(LimitesSprint.NomMax);
        RuleFor(x => x.DateFin).GreaterThanOrEqualTo(x => x.DateDebut).WithMessage("La fin du sprint ne peut pas précéder son début.");
    }
}
