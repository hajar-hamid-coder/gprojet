using FluentValidation;

namespace Gprojet.Backend.Contracts.Organisation;

public sealed class CreerDelegationDtoValidator : AbstractValidator<CreerDelegationDto>
{
    public CreerDelegationDtoValidator()
    {
        RuleFor(x => x.DelegataireId).NotEmpty();
        RuleFor(x => x.EntiteId).NotEmpty();
        RuleFor(x => x.DateFin).GreaterThanOrEqualTo(x => x.DateDebut).WithMessage("La date de fin précède la date de début.");
        RuleFor(x => x.Motif).MaximumLength(200);
        RuleFor(x => x).Must(x => x.PeutCreerProjet || x.PeutAffecter || x.PeutValider)
            .WithName("Droits").WithMessage("Une délégation accorde au moins un droit.");
    }
}
