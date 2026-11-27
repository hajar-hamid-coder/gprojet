using FluentValidation;

namespace Gprojet.Backend.Contracts.Planification;

public sealed class SaisieMembresSprintDtoValidator : AbstractValidator<SaisieMembresSprintDto>
{
    public SaisieMembresSprintDtoValidator()
    {
        RuleFor(x => x.Membres).NotNull();
        RuleForEach(x => x.Membres).ChildRules(m =>
        {
            m.RuleFor(x => x.AgentId).NotEmpty();
            m.RuleFor(x => x.DisponibiliteJh).InclusiveBetween(0m, LimitesSprint.DisponibiliteMaxJh).When(x => x.DisponibiliteJh is not null);
        });
        RuleFor(x => x.Membres).Must(l => l.Select(m => m.AgentId).Distinct().Count() == l.Count).WithMessage("Un agent ne figure qu'une fois dans l'équipe du sprint.");
    }
}
