using FluentValidation;

namespace Gprojet.Backend.Contracts.Modelisation;

public sealed class SaisieIndexDtoValidator : AbstractValidator<SaisieIndexDto>
{
    public SaisieIndexDtoValidator() => RuleFor(x => x.Nom).NomTechnique();
}
