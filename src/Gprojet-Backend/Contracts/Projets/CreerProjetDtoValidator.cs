using FluentValidation;

namespace Gprojet.Backend.Contracts.Projets;

public sealed class CreerProjetDtoValidator : AbstractValidator<CreerProjetDto>
{
    public CreerProjetDtoValidator()
    {
        RuleFor(x => x.Intitule).NotEmpty().MaximumLength(250);
        RuleFor(x => x.TypeProjetId).NotEmpty();
        RuleFor(x => x.Priorite).IsInEnum();
        RuleFor(x => x.Classification).IsInEnum();
        RuleFor(x => x.DateFinPrevue).GreaterThanOrEqualTo(x => x.DateDebutPrevue)
            .When(x => x.DateDebutPrevue is not null && x.DateFinPrevue is not null)
            .WithMessage("La date de fin prévue précède la date de début prévue.");
        RuleFor(x => x.EntiteId).NotEqual(Guid.Empty).When(x => x.EntiteId is not null);
    }
}
