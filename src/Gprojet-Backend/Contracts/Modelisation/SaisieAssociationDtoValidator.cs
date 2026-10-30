using FluentValidation;

namespace Gprojet.Backend.Contracts.Modelisation;

public sealed class SaisieAssociationDtoValidator : AbstractValidator<SaisieAssociationDto>
{
    public SaisieAssociationDtoValidator()
    {
        RuleFor(x => x.Nom).NotEmpty().MaximumLength(100);
        RuleFor(x => x.NomTechnique).NomTechnique();
        RuleFor(x => x.Nature).IsInEnum();
        RuleFor(x => x.RegleSuppression).IsInEnum();
    }
}
