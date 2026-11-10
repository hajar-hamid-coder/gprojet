using FluentValidation;

namespace Gprojet.Backend.Contracts.Exigences;

public sealed class SaisieUserStoryDtoValidator : AbstractValidator<SaisieUserStoryDto>
{
    public SaisieUserStoryDtoValidator()
    {
        RuleFor(x => x.EnTantQue).NotEmpty().MaximumLength(LimitesExigences.EnTantQueMax);
        RuleFor(x => x.JeVeux).NotEmpty().MaximumLength(LimitesExigences.TexteMax);
        RuleFor(x => x.AfinDe).MaximumLength(LimitesExigences.TexteMax);
        RuleFor(x => x.Priorite).IsInEnum();
        RuleFor(x => x.Statut).IsInEnum();
    }
}
