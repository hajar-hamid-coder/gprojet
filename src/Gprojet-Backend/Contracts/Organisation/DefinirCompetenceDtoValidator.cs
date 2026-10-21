using FluentValidation;

namespace Gprojet.Backend.Contracts.Organisation;

public sealed class DefinirCompetenceDtoValidator : AbstractValidator<DefinirCompetenceDto>
{
    public DefinirCompetenceDtoValidator() => RuleFor(x => x.Niveau).InclusiveBetween((short)1, (short)5);
}
