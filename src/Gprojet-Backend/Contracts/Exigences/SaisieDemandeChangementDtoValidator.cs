using FluentValidation;

namespace Gprojet.Backend.Contracts.Exigences;

public sealed class SaisieDemandeChangementDtoValidator : AbstractValidator<SaisieDemandeChangementDto>
{
    public SaisieDemandeChangementDtoValidator()
    {
        RuleFor(x => x.Titre).NotEmpty().MaximumLength(LimitesExigences.TitreMax);
        RuleFor(x => x.Description).NotEmpty().MaximumLength(LimitesExigences.TexteMax);
        RuleFor(x => x.TitrePropose).MaximumLength(LimitesExigences.TitreMax);
        RuleFor(x => x.DescriptionProposee).MaximumLength(LimitesExigences.TexteMax);
        RuleFor(x => x.ExigenceId).NotNull().When(x => x.TitrePropose is not null || x.DescriptionProposee is not null)
            .WithMessage("Des champs proposés exigent une exigence cible.");
    }
}
