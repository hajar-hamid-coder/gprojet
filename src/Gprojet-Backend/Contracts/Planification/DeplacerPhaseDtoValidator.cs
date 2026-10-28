using FluentValidation;

namespace Gprojet.Backend.Contracts.Planification;

public sealed class DeplacerPhaseDtoValidator : AbstractValidator<DeplacerPhaseDto>
{
    public DeplacerPhaseDtoValidator() => RuleFor(x => x.Ordre).GreaterThan((short)0);
}
