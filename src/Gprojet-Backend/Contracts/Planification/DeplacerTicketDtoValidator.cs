using FluentValidation;

namespace Gprojet.Backend.Contracts.Planification;

public sealed class DeplacerTicketDtoValidator : AbstractValidator<DeplacerTicketDto>
{
    public DeplacerTicketDtoValidator() => RuleFor(x => x.Rang).GreaterThan(0);
}
