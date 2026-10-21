using FluentValidation;

namespace Gprojet.Backend.Contracts.Organisation;

public sealed class DefinirJourFerieDtoValidator : AbstractValidator<DefinirJourFerieDto>
{
    public DefinirJourFerieDtoValidator()
    {
        RuleFor(x => x.DateFerie).NotEmpty();
        RuleFor(x => x.Libelle).NotEmpty().MaximumLength(150);
    }
}
