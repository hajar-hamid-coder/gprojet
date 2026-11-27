using FluentValidation;

namespace Gprojet.Backend.Contracts.Planification;

public sealed class SaisieSprintTicketDtoValidator : AbstractValidator<SaisieSprintTicketDto>
{
    public SaisieSprintTicketDtoValidator() => RuleFor(x => x.TicketId).NotEmpty();
}
