using FluentValidation;

namespace Gprojet.Backend.Contracts.Planification;

public sealed class DeplacerTacheDtoValidator : AbstractValidator<DeplacerTacheDto>
{
    public DeplacerTacheDtoValidator() => RuleFor(x => x.Ordre).GreaterThan((short)0);
}
