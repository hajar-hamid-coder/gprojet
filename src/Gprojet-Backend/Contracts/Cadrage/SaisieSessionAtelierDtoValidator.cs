using FluentValidation;

namespace Gprojet.Backend.Contracts.Cadrage;

public sealed class SaisieSessionAtelierDtoValidator : AbstractValidator<SaisieSessionAtelierDto>
{
    public SaisieSessionAtelierDtoValidator()
    {
        RuleFor(x => x.Titre).NotEmpty().MaximumLength(200);
        RuleFor(x => x.TypeAtelier).IsInEnum();
    }
}
