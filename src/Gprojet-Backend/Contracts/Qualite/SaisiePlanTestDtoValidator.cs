using FluentValidation;

namespace Gprojet.Backend.Contracts.Qualite;

public sealed class SaisiePlanTestDtoValidator : AbstractValidator<SaisiePlanTestDto>
{
    public SaisiePlanTestDtoValidator()
    {
        RuleFor(x => x.Titre).NotEmpty().MaximumLength(LimitesQualite.PlanTitreMax);
        RuleFor(x => x.Description).MaximumLength(LimitesQualite.TexteMax);
        RuleFor(x => x.VersionCible).MaximumLength(LimitesQualite.VersionMax);
    }
}
