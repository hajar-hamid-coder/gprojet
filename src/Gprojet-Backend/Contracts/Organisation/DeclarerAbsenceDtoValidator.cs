using FluentValidation;

namespace Gprojet.Backend.Contracts.Organisation;

public sealed class DeclarerAbsenceDtoValidator : AbstractValidator<DeclarerAbsenceDto>
{
    public DeclarerAbsenceDtoValidator()
    {
        RuleFor(x => x.DateFin).GreaterThanOrEqualTo(x => x.DateDebut).WithMessage("La date de fin précède la date de début.");
        RuleFor(x => x.Type).IsInEnum();
        RuleFor(x => x.Commentaire).MaximumLength(300);
        RuleFor(x => x.DateFin).Equal(x => x.DateDebut).When(x => x.DemiJournee)
            .WithMessage("Une demi-journée porte sur une seule journée.");
    }
}
