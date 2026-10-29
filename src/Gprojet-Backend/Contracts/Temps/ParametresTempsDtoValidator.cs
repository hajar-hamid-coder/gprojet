using FluentValidation;

namespace Gprojet.Backend.Contracts.Temps;

public sealed class ParametresTempsDtoValidator : AbstractValidator<ParametresTempsDto>
{
    public ParametresTempsDtoValidator() => RuleFor(x => x.HeuresParJour).GreaterThan(0).LessThanOrEqualTo(24);
}
