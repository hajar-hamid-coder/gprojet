using FluentValidation;

namespace Gprojet.Backend.Contracts.Exigences;

public sealed class SaisieRegleGestionDtoValidator : AbstractValidator<SaisieRegleGestionDto>
{
    public SaisieRegleGestionDtoValidator()
    {
        RuleFor(x => x.Titre).NotEmpty().MaximumLength(LimitesExigences.TitreMax);
        RuleFor(x => x.Description).NotEmpty().MaximumLength(LimitesExigences.TexteMax);
    }
}
