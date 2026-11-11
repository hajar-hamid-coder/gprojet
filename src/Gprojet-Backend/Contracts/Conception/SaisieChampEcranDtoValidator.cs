using FluentValidation;

namespace Gprojet.Backend.Contracts.Conception;

public sealed class SaisieChampEcranDtoValidator : AbstractValidator<SaisieChampEcranDto>
{
    public SaisieChampEcranDtoValidator()
    {
        RuleFor(x => x.Libelle).NotEmpty().MaximumLength(LimitesConception.LibelleMax);
        RuleFor(x => x.NomTechnique).NotEmpty().MaximumLength(LimitesConception.NomTechniqueMax)
            .Matches("^[A-Za-z][A-Za-z0-9_]*$").WithMessage("Le nom technique commence par une lettre et ne contient que lettres, chiffres et _.");
        RuleFor(x => x.TypeChamp).IsInEnum();
        RuleFor(x => x.RegleValidation).MaximumLength(LimitesConception.RegleMax);
        RuleFor(x => x.Source).MaximumLength(LimitesConception.SourceMax);
    }
}
