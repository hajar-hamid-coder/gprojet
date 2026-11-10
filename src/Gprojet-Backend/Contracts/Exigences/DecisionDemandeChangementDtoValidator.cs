using FluentValidation;

namespace Gprojet.Backend.Contracts.Exigences;

public sealed class DecisionDemandeChangementDtoValidator : AbstractValidator<DecisionDemandeChangementDto>
{
    public DecisionDemandeChangementDtoValidator() => RuleFor(x => x.Motif).MaximumLength(LimitesExigences.TexteMax);
}
