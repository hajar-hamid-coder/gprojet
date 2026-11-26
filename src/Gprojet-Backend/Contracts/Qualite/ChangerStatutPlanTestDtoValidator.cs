using FluentValidation;

namespace Gprojet.Backend.Contracts.Qualite;

public sealed class ChangerStatutPlanTestDtoValidator : AbstractValidator<ChangerStatutPlanTestDto>
{
    public ChangerStatutPlanTestDtoValidator() => RuleFor(x => x.Statut).IsInEnum();
}
