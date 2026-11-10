using FluentValidation;

namespace Gprojet.Backend.Contracts.Exigences;

public sealed class ChangerStatutExigenceDtoValidator : AbstractValidator<ChangerStatutExigenceDto>
{
    public ChangerStatutExigenceDtoValidator() => RuleFor(x => x.Statut).IsInEnum();
}
