using FluentValidation;
using Gprojet.Backend.Contracts.Projets;

namespace Gprojet.Backend.Contracts.Planification;

public sealed class SaisiePhaseDtoValidator : AbstractValidator<SaisiePhaseDto>
{
    public SaisiePhaseDtoValidator()
    {
        RuleFor(x => x.Nom).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Code).MaximumLength(30);
        RuleFor(x => x.Ordre).GreaterThan((short)0);
        RuleFor(x => x.PctMinChevauchement).InclusiveBetween(0m, 100m);
        RuleFor(x => x.PctMinChevauchement).NotNull()
            .When(x => x.ModeEnchainement == ModeEnchainementPhase.Chevauchement)
            .WithMessage("Le pourcentage de chevauchement est obligatoire en mode CHEVAUCHEMENT.");
        RuleFor(x => x.DateFinPrevue).GreaterThanOrEqualTo(x => x.DateDebutPrevue)
            .When(x => x.DateDebutPrevue is not null && x.DateFinPrevue is not null);
    }
}
