using FluentValidation;

namespace Gprojet.Backend.Contracts.Modelisation;

public sealed class SaisieLienDiagrammeDtoValidator : AbstractValidator<SaisieLienDiagrammeDto>
{
    public SaisieLienDiagrammeDtoValidator()
    {
        RuleFor(x => x.Association).NotNull().SetValidator(new SaisieAssociationDtoValidator());
        RuleFor(x => x.Source).NotNull().SetValidator(new SaisiePatteDtoValidator());
        RuleFor(x => x.Cible).NotNull().SetValidator(new SaisiePatteDtoValidator());
        RuleFor(x => x.X).Coordonnee();
        RuleFor(x => x.Y).Coordonnee();
    }
}
