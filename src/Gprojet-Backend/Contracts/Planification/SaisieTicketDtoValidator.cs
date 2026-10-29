using FluentValidation;

namespace Gprojet.Backend.Contracts.Planification;

public sealed class SaisieTicketDtoValidator : AbstractValidator<SaisieTicketDto>
{
    private const decimal HeuresMax = 999999.99m;

    public SaisieTicketDtoValidator()
    {
        RuleFor(x => x.Titre).NotEmpty().MaximumLength(250);
        RuleFor(x => x.Environnement).MaximumLength(50);
        RuleFor(x => x.Rang).GreaterThan(0);
        RuleFor(x => x.EstimationH).InclusiveBetween(0m, HeuresMax);
        RuleFor(x => x.ResteAFaireH).InclusiveBetween(0m, HeuresMax);
    }
}
