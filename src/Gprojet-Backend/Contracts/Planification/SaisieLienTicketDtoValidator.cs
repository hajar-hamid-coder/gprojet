using FluentValidation;

namespace Gprojet.Backend.Contracts.Planification;

public sealed class SaisieLienTicketDtoValidator : AbstractValidator<SaisieLienTicketDto>
{
    public SaisieLienTicketDtoValidator() => RuleFor(x => x.CibleId).NotEmpty();
}
