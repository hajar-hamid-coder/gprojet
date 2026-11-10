using FluentValidation;

namespace Gprojet.Backend.Contracts.Cadrage;

public sealed class SaisiePostItDtoValidator : AbstractValidator<SaisiePostItDto>
{
    public SaisiePostItDtoValidator()
    {
        RuleFor(x => x.Libelle).NotEmpty().MaximumLength(LimitesCadrage.LibelleMax);
        RuleFor(x => x.Groupe).MaximumLength(LimitesCadrage.GroupeMax);
        RuleFor(x => x.PositionX).InclusiveBetween(0m, LimitesCadrage.PositionMax);
        RuleFor(x => x.PositionY).InclusiveBetween(0m, LimitesCadrage.PositionMax);
    }
}
