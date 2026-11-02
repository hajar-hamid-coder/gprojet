using FluentValidation;

namespace Gprojet.Backend.Contracts.Modelisation;

public sealed class SaisieElementDiagrammeDtoValidator : AbstractValidator<SaisieElementDiagrammeDto>
{
    public SaisieElementDiagrammeDtoValidator()
    {
        RuleFor(x => x.TypeElement).Must(t => t is TypeElementDiagrammeDto.Entite or TypeElementDiagrammeDto.Association or TypeElementDiagrammeDto.Enumeration)
            .WithMessage("Seules les entités, associations et énumérations se placent sur un diagramme MCD ou de classes.");
        RuleFor(x => x.ElementId).NotEmpty();
        RuleFor(x => x.X).Coordonnee();
        RuleFor(x => x.Y).Coordonnee();
        RuleFor(x => x.Largeur).Dimension();
        RuleFor(x => x.Hauteur).Dimension();
    }
}
