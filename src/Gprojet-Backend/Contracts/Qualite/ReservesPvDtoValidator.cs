using FluentValidation;

namespace Gprojet.Backend.Contracts.Qualite;

public sealed class ReservesPvDtoValidator : AbstractValidator<ReservesPvDto>
{
    public ReservesPvDtoValidator() => RuleFor(x => x.Reserves).MaximumLength(LimitesQualite.TexteMax);
}
