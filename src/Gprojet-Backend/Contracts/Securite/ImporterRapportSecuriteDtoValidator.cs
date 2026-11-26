using FluentValidation;

namespace Gprojet.Backend.Contracts.Securite;

public sealed class ImporterRapportSecuriteDtoValidator : AbstractValidator<ImporterRapportSecuriteDto>
{
    public ImporterRapportSecuriteDtoValidator()
    {
        RuleFor(x => x.TacheId).NotEmpty();
        RuleFor(x => x.Source).Must(s => s is SourceDeVulnerabilite.Sast or SourceDeVulnerabilite.Dast or SourceDeVulnerabilite.Dependances or SourceDeVulnerabilite.Conteneurs)
            .WithMessage("Source d'import : SAST, DAST, DEPENDANCES ou CONTENEURS.");
        RuleFor(x => x.Rapport).NotEmpty().MaximumLength(LimitesSecurite.RapportMax);
    }
}
