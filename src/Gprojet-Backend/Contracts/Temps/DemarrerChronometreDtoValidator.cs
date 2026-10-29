using FluentValidation;

namespace Gprojet.Backend.Contracts.Temps;

public sealed class DemarrerChronometreDtoValidator : AbstractValidator<DemarrerChronometreDto>
{
    public DemarrerChronometreDtoValidator()
    {
        RuleFor(x => x.TicketId).NotEmpty();
        RuleFor(x => x.CategorieId).NotEqual(Guid.Empty);
    }
}
