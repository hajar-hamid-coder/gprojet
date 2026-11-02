using FluentValidation;

namespace Gprojet.Backend.Contracts.Modelisation;

public sealed class PositionElementDtoValidator : AbstractValidator<PositionElementDto>
{
    public PositionElementDtoValidator()
    {
        RuleFor(x => x.X).Coordonnee();
        RuleFor(x => x.Y).Coordonnee();
        RuleFor(x => x.Largeur).Dimension();
        RuleFor(x => x.Hauteur).Dimension();
    }
}
