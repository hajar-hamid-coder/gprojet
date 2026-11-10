using FluentValidation;

namespace Gprojet.Backend.Contracts.Exigences;

public sealed class SaisieExigenceDtoValidator : AbstractValidator<SaisieExigenceDto>
{
    public SaisieExigenceDtoValidator()
    {
        RuleFor(x => x.TypeExigence).IsInEnum();
        RuleFor(x => x.Titre).NotEmpty().MaximumLength(LimitesExigences.TitreMax);
        RuleFor(x => x.Description).MaximumLength(LimitesExigences.TexteMax);
        RuleFor(x => x.Priorite).IsInEnum();
        RuleFor(x => x.Source).MaximumLength(LimitesExigences.SourceMax);
    }
}
