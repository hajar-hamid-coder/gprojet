using FluentValidation;

namespace Gprojet.Backend.Contracts.Modelisation;

public sealed class SaisieEnumerationDtoValidator : AbstractValidator<SaisieEnumerationDto>
{
    public SaisieEnumerationDtoValidator()
    {
        RuleFor(x => x.ModuleId).NotEmpty();
        RuleFor(x => x.Nom).NotEmpty().MaximumLength(100);
        RuleFor(x => x.NomTechnique).NomTechnique();
        RuleFor(x => x.Stockage).IsInEnum();
    }
}
