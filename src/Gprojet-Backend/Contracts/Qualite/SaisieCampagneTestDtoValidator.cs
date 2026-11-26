using FluentValidation;

namespace Gprojet.Backend.Contracts.Qualite;

public sealed class SaisieCampagneTestDtoValidator : AbstractValidator<SaisieCampagneTestDto>
{
    public SaisieCampagneTestDtoValidator()
    {
        RuleFor(x => x.PlanTestId).NotEmpty();
        RuleFor(x => x.Titre).NotEmpty().MaximumLength(LimitesQualite.CampagneTitreMax);
        RuleFor(x => x.Version).NotEmpty().MaximumLength(LimitesQualite.VersionMax);
        RuleFor(x => x.TypeCampagne).IsInEnum();
    }
}
