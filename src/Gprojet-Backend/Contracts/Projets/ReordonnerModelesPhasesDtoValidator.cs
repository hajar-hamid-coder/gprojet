using FluentValidation;

namespace Gprojet.Backend.Contracts.Projets;

public sealed class ReordonnerModelesPhasesDtoValidator : AbstractValidator<ReordonnerModelesPhasesDto>
{
    public ReordonnerModelesPhasesDtoValidator() =>
        RuleFor(x => x.Ids).NotNull().Must(ids => ids is null || ids.Distinct().Count() == ids.Count).WithMessage("La liste contient des doublons.");
}
