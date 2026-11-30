using FluentValidation;

namespace Gprojet.Backend.Contracts.Commun;

public sealed class SaisieRequeteDtoValidator : AbstractValidator<SaisieRequeteDto>
{
    public SaisieRequeteDtoValidator()
    {
        RuleFor(x => x.Cible).IsInEnum();
        RuleFor(x => x.Requete).NotEmpty().MaximumLength(LimitesVue.RequeteMax);
    }
}
