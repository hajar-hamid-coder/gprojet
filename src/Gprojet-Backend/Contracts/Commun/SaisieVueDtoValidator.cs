using FluentValidation;

namespace Gprojet.Backend.Contracts.Commun;

public sealed class SaisieVueDtoValidator : AbstractValidator<SaisieVueDto>
{
    public SaisieVueDtoValidator()
    {
        RuleFor(x => x.Nom).NotEmpty().MaximumLength(LimitesVue.NomMax);
        RuleFor(x => x.Cible).IsInEnum();
        RuleFor(x => x.Requete).NotEmpty().MaximumLength(LimitesVue.RequeteMax);
    }
}
