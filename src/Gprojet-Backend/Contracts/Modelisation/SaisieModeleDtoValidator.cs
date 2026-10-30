using FluentValidation;

namespace Gprojet.Backend.Contracts.Modelisation;

public sealed class SaisieModeleDtoValidator : AbstractValidator<SaisieModeleDto>
{
    public SaisieModeleDtoValidator()
    {
        RuleFor(x => x.Nom).NotEmpty().MaximumLength(150);
        RuleFor(x => x.NamespaceRacine).EspaceDeNoms();
    }
}
