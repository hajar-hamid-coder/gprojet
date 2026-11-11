using FluentValidation;

namespace Gprojet.Backend.Contracts.Conception;

public sealed class ReordonnerChampsDtoValidator : AbstractValidator<ReordonnerChampsDto>
{
    public ReordonnerChampsDtoValidator()
    {
        RuleFor(x => x.ChampIds).NotNull().Must(l => l is null || l.Count <= LimitesConception.ChampsMaxParEcran)
            .WithMessage("Trop de champs.");
    }
}
