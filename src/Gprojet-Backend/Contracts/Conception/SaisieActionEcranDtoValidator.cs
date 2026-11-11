using FluentValidation;

namespace Gprojet.Backend.Contracts.Conception;

public sealed class SaisieActionEcranDtoValidator : AbstractValidator<SaisieActionEcranDto>
{
    public SaisieActionEcranDtoValidator()
    {
        RuleFor(x => x.Libelle).NotEmpty().MaximumLength(LimitesConception.LibelleMax);
        RuleFor(x => x.TypeAction).IsInEnum();
        RuleFor(x => x.EndpointApi).MaximumLength(LimitesConception.EndpointMax);
        RuleFor(x => x.Message).MaximumLength(LimitesConception.MessageMax);
    }
}
