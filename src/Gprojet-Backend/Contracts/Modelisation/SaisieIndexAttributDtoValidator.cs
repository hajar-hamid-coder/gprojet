using FluentValidation;

namespace Gprojet.Backend.Contracts.Modelisation;

public sealed class SaisieIndexAttributDtoValidator : AbstractValidator<SaisieIndexAttributDto>
{
    public SaisieIndexAttributDtoValidator()
    {
        RuleFor(x => x.AttributId).NotEmpty();
        RuleFor(x => x.Ordre).GreaterThan((short)0);
    }
}
