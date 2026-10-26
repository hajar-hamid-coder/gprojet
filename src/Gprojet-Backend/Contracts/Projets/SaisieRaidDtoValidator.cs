using FluentValidation;

namespace Gprojet.Backend.Contracts.Projets;

public sealed class SaisieRaidDtoValidator : AbstractValidator<SaisieRaidDto>
{
    public SaisieRaidDtoValidator()
    {
        RuleFor(x => x.Type).IsInEnum();
        RuleFor(x => x.Statut).IsInEnum();
        RuleFor(x => x.Titre).NotEmpty().MaximumLength(250);
        RuleFor(x => x.Probabilite).NotNull().When(x => x.Type == TypeDeRaid.Risque).WithMessage("La probabilité est obligatoire pour un risque.");
        RuleFor(x => x.Impact).NotNull().When(x => x.Type == TypeDeRaid.Risque).WithMessage("L'impact est obligatoire pour un risque.");
        RuleFor(x => x.Probabilite!.Value).InclusiveBetween((short)1, (short)5).When(x => x.Probabilite is not null).WithName("Probabilite");
        RuleFor(x => x.Impact!.Value).InclusiveBetween((short)1, (short)5).When(x => x.Impact is not null).WithName("Impact");
        RuleFor(x => x.ResponsableId).NotEqual(Guid.Empty);
    }
}
