using FluentValidation;

namespace Gprojet.Backend.Contracts.Exigences;

public sealed class SaisieTermeGlossaireDtoValidator : AbstractValidator<SaisieTermeGlossaireDto>
{
    public SaisieTermeGlossaireDtoValidator()
    {
        RuleFor(x => x.Terme).NotEmpty().MaximumLength(LimitesExigences.TermeMax);
        RuleFor(x => x.Definition).NotEmpty().MaximumLength(LimitesExigences.TexteMax);
        RuleFor(x => x.Synonymes).MaximumLength(LimitesExigences.SynonymesMax);
    }
}
