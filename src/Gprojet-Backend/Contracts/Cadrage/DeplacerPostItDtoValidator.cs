using FluentValidation;

namespace Gprojet.Backend.Contracts.Cadrage;

public sealed class DeplacerPostItDtoValidator : AbstractValidator<DeplacerPostItDto>
{
    public DeplacerPostItDtoValidator()
    {
        RuleFor(x => x.Groupe).MaximumLength(LimitesCadrage.GroupeMax);
        RuleFor(x => x.PositionX).InclusiveBetween(0m, LimitesCadrage.PositionMax);
        RuleFor(x => x.PositionY).InclusiveBetween(0m, LimitesCadrage.PositionMax);
    }
}
