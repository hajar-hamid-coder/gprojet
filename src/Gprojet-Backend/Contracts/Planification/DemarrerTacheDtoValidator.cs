using FluentValidation;

namespace Gprojet.Backend.Contracts.Planification;

public sealed class DemarrerTacheDtoValidator : AbstractValidator<DemarrerTacheDto>
{
    public DemarrerTacheDtoValidator() => RuleFor(x => x.Justification).MaximumLength(4000);
}
