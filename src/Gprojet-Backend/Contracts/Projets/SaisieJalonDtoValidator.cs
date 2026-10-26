using FluentValidation;

namespace Gprojet.Backend.Contracts.Projets;

public sealed class SaisieJalonDtoValidator : AbstractValidator<SaisieJalonDto>
{
    public SaisieJalonDtoValidator()
    {
        RuleFor(x => x.Libelle).NotEmpty().MaximumLength(200);
        RuleFor(x => x.PhaseId).NotEqual(Guid.Empty);
    }
}
