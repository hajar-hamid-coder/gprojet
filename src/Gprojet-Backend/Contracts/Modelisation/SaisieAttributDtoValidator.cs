using System.Text.RegularExpressions;
using FluentValidation;

namespace Gprojet.Backend.Contracts.Modelisation;

public sealed class SaisieAttributDtoValidator : AbstractValidator<SaisieAttributDto>
{
    public SaisieAttributDtoValidator()
    {
        RuleFor(x => x.Nom).NotEmpty().MaximumLength(100);
        RuleFor(x => x.NomTechnique).NomTechnique();
        RuleFor(x => x.LibelleUi).MaximumLength(150);
        RuleFor(x => x.TypeLogique).IsInEnum();
        RuleFor(x => x.Visibilite).IsInEnum();
        RuleFor(x => x.ControleUi).IsInEnum();
        RuleFor(x => x.ValeurDefaut).MaximumLength(200)
            .Matches(ReglesModelisation.MotifValeurDefautSql, RegexOptions.IgnoreCase).When(x => x.ValeurDefaut is not null)
            .WithMessage("La valeur par défaut doit être un nombre, true, false, null, un texte entre apostrophes ('…', apostrophe interne doublée) "
                         + "ou now(), current_date, current_timestamp, uuidv7(), gen_random_uuid().");
        RuleFor(x => x.RegexValidation).MaximumLength(300);
        RuleFor(x => x.ValeurMin).MaximumLength(50);
        RuleFor(x => x.ValeurMax).MaximumLength(50);
        RuleFor(x => x.Ordre).GreaterThan((short)0);
        RuleFor(x => x.Longueur).GreaterThan(0);
        RuleFor(x => x.PrecisionNum).InclusiveBetween((short)1, (short)38);
        RuleFor(x => x.Echelle).GreaterThanOrEqualTo((short)0);
        RuleFor(x => x.Longueur).Null().When(x => x.TypeLogique != TypeLogiqueDto.Texte)
            .WithMessage("La longueur ne s'applique qu'au type TEXTE.");
        RuleFor(x => x.PrecisionNum).NotNull().When(x => x.TypeLogique == TypeLogiqueDto.Decimal)
            .WithMessage("La précision est obligatoire pour le type DECIMAL.");
        RuleFor(x => x.PrecisionNum).Null().When(x => x.TypeLogique != TypeLogiqueDto.Decimal)
            .WithMessage("La précision ne s'applique qu'au type DECIMAL.");
        RuleFor(x => x.Echelle).Null().When(x => x.TypeLogique != TypeLogiqueDto.Decimal)
            .WithMessage("L'échelle ne s'applique qu'au type DECIMAL.");
        RuleFor(x => x.Echelle).LessThanOrEqualTo(x => x.PrecisionNum)
            .When(x => x.Echelle is not null && x.PrecisionNum is not null)
            .WithMessage("L'échelle ne peut pas dépasser la précision.");
        RuleFor(x => x.EnumerationId).NotNull().When(x => x.TypeLogique == TypeLogiqueDto.Enum)
            .WithMessage("Une énumération est obligatoire pour le type ENUM.");
        RuleFor(x => x.EnumerationId).Null().When(x => x.TypeLogique != TypeLogiqueDto.Enum)
            .WithMessage("Une énumération n'est admise que pour le type ENUM.");
    }
}
