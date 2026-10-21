using FluentValidation;

namespace Gprojet.Backend.Contracts.Organisation;

public sealed class MuterAgentDtoValidator : AbstractValidator<MuterAgentDto>
{
    public MuterAgentDtoValidator()
    {
        RuleFor(x => x.NouvelleEntiteId).NotEmpty();
        RuleFor(x => x.Motif).MaximumLength(200);
    }
}
