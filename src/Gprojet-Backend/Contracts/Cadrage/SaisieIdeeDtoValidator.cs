using FluentValidation;

namespace Gprojet.Backend.Contracts.Cadrage;

public sealed class SaisieIdeeDtoValidator : AbstractValidator<SaisieIdeeDto>
{
    private const int TexteMax = 4000;

    public SaisieIdeeDtoValidator()
    {
        RuleFor(x => x.Titre).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Contexte).MaximumLength(TexteMax);
        RuleFor(x => x.Problematique).MaximumLength(TexteMax);
        RuleFor(x => x.Objectifs).MaximumLength(TexteMax);
        RuleFor(x => x.Beneficiaires).MaximumLength(TexteMax);
        RuleFor(x => x.ContraintesReglementaires).MaximumLength(TexteMax);
        RuleFor(x => x.Statut).IsInEnum().NotEqual(StatutDeIdee.Convertie).WithMessage("Une idée devient « convertie » par la conversion en exigence.");
        RuleFor(x => x.Valeur).InclusiveBetween((short)1, (short)5).When(x => x.Valeur is not null);
        RuleFor(x => x.Effort).InclusiveBetween((short)1, (short)5).When(x => x.Effort is not null);
    }
}
