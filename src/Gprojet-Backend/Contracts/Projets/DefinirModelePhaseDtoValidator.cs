using FluentValidation;

namespace Gprojet.Backend.Contracts.Projets;

public sealed class DefinirModelePhaseDtoValidator : AbstractValidator<DefinirModelePhaseDto>
{
    public DefinirModelePhaseDtoValidator()
    {
        RuleFor(x => x.Nom).NotEmpty().MaximumLength(150);
        RuleFor(x => x.ModeEnchainement).IsInEnum();
        RuleFor(x => x.PctMinChevauchement).NotNull().InclusiveBetween(0m, 100m)
            .When(x => x.ModeEnchainement == ModeEnchainementPhase.Chevauchement)
            .WithMessage("Le pourcentage minimal de chevauchement (0 à 100) est obligatoire en mode chevauchement.");
        RuleFor(x => x.PctMinChevauchement).Null()
            .When(x => x.ModeEnchainement != ModeEnchainementPhase.Chevauchement)
            .WithMessage("Le pourcentage de chevauchement n'est admis qu'en mode chevauchement.");
    }
}
