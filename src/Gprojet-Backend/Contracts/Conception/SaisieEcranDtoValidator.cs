using FluentValidation;

namespace Gprojet.Backend.Contracts.Conception;

public sealed class SaisieEcranDtoValidator : AbstractValidator<SaisieEcranDto>
{
    public SaisieEcranDtoValidator()
    {
        RuleFor(x => x.Nom).NotEmpty().MaximumLength(LimitesConception.NomMax);
        RuleFor(x => x.TypeEcran).IsInEnum();
        RuleFor(x => x.Statut).IsInEnum();
        RuleFor(x => x.ModuleFonctionnel).MaximumLength(LimitesConception.ModuleMax);
        RuleFor(x => x.Description).MaximumLength(LimitesConception.DescriptionMax);
        RuleFor(x => x.ProfilsAutorises).MaximumLength(LimitesConception.ProfilsMax);
    }
}
