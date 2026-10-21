using FluentValidation;

namespace Gprojet.Backend.Contracts.Organisation;

public sealed class ModifierAgentDtoValidator : AbstractValidator<ModifierAgentDto>
{
    public ModifierAgentDtoValidator()
    {
        RuleFor(x => x.Nom).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Prenom).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Email).NotEmpty().MaximumLength(254).EmailAddress();
        RuleFor(x => x.Telephone).MaximumLength(30);
        RuleFor(x => x.FonctionId).NotEqual(Guid.Empty);
        RuleFor(x => x.CapaciteHebdoH).InclusiveBetween(0m, 80m);
    }
}
