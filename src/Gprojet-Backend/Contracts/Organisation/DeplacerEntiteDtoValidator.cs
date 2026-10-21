using FluentValidation;

namespace Gprojet.Backend.Contracts.Organisation;

public sealed class DeplacerEntiteDtoValidator : AbstractValidator<DeplacerEntiteDto>
{
    public DeplacerEntiteDtoValidator() => RuleFor(x => x.NouveauParentId).NotEmpty();
}
