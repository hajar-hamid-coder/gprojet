using FluentValidation;

namespace Gprojet.Backend.Contracts.Planification;

public sealed class ActionVersTicketDtoValidator : AbstractValidator<ActionVersTicketDto>
{
    public ActionVersTicketDtoValidator() => RuleFor(x => x.TacheId).NotEmpty();
}
