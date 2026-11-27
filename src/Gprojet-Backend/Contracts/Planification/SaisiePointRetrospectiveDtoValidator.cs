using FluentValidation;

namespace Gprojet.Backend.Contracts.Planification;

public sealed class SaisiePointRetrospectiveDtoValidator : AbstractValidator<SaisiePointRetrospectiveDto>
{
    public SaisiePointRetrospectiveDtoValidator()
    {
        RuleFor(x => x.TypePoint).IsInEnum();
        RuleFor(x => x.Texte).NotEmpty().MaximumLength(LimitesSprint.TexteRetroMax);
    }
}
