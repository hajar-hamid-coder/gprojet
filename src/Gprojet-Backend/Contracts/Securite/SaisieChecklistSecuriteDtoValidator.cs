using FluentValidation;

namespace Gprojet.Backend.Contracts.Securite;

public sealed class SaisieChecklistSecuriteDtoValidator : AbstractValidator<SaisieChecklistSecuriteDto>
{
    public SaisieChecklistSecuriteDtoValidator()
    {
        RuleFor(x => x.Referentiel).Must(r => r is ReferentielDeSecurite.OwaspTop10 or ReferentielDeSecurite.Asvs)
            .WithMessage("Modèles disponibles : OWASP_TOP10 ou ASVS.");
        RuleFor(x => x.Titre).MaximumLength(200);
    }
}
