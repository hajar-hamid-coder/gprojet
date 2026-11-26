using FluentValidation;

namespace Gprojet.Backend.Contracts.Qualite;

public sealed class ImporterRapportJunitDtoValidator : AbstractValidator<ImporterRapportJunitDto>
{
    public ImporterRapportJunitDtoValidator()
    {
        RuleFor(x => x.Rapport).NotEmpty().MaximumLength(LimitesQualite.RapportMax);
        RuleFor(x => x.PipelineId).MaximumLength(LimitesQualite.PipelineIdMax);
    }
}
