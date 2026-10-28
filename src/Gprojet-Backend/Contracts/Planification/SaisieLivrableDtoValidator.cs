using FluentValidation;

namespace Gprojet.Backend.Contracts.Planification;

public sealed class SaisieLivrableDtoValidator : AbstractValidator<SaisieLivrableDto>
{
    public SaisieLivrableDtoValidator()
    {
        RuleFor(x => x.Libelle).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Statut).IsInEnum();
    }
}
