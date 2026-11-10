using FluentValidation;

namespace Gprojet.Backend.Contracts.Cadrage;

public sealed class DemarrerMinuteurDtoValidator : AbstractValidator<DemarrerMinuteurDto>
{
    public DemarrerMinuteurDtoValidator() =>
        RuleFor(x => x.DureeMin).InclusiveBetween((short)1, (short)LimitesCadrage.MinuteurMaxMinutes);
}
