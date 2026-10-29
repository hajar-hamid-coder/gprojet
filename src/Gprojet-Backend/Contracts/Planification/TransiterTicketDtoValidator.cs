using FluentValidation;

namespace Gprojet.Backend.Contracts.Planification;

public sealed class TransiterTicketDtoValidator : AbstractValidator<TransiterTicketDto>
{
    public TransiterTicketDtoValidator() => RuleFor(x => x.StatutVersId).NotEmpty();
}
