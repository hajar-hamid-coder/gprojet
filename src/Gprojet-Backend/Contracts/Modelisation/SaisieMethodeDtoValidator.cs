using FluentValidation;

namespace Gprojet.Backend.Contracts.Modelisation;

public sealed class SaisieMethodeDtoValidator : AbstractValidator<SaisieMethodeDto>
{
    public SaisieMethodeDtoValidator()
    {
        RuleFor(x => x.Nom).Identifiant();
        RuleFor(x => x.TypeRetour).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Visibilite).IsInEnum();
        RuleFor(x => x.CoucheCible).IsInEnum();
        RuleFor(x => x.Ordre).GreaterThan((short)0);
    }
}
