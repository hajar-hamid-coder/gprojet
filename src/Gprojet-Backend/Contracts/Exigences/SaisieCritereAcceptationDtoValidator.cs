using System.Linq.Expressions;
using FluentValidation;

namespace Gprojet.Backend.Contracts.Exigences;

/// <summary>Forme Gherkin : trois clauses (Étant donné / Quand / Alors), chacune non vide, d'une seule ligne et bornée.</summary>
public sealed class SaisieCritereAcceptationDtoValidator : AbstractValidator<SaisieCritereAcceptationDto>
{
    public SaisieCritereAcceptationDtoValidator()
    {
        Clause(x => x.EtantDonne);
        Clause(x => x.Quand);
        Clause(x => x.Alors);
    }

    private void Clause(Expression<Func<SaisieCritereAcceptationDto, string>> clause) =>
        RuleFor(clause).NotEmpty().MaximumLength(LimitesExigences.CritereMax)
            .Must(t => t is null || (!t.Contains('\n') && !t.Contains('\r'))).WithMessage("Chaque clause tient sur une seule ligne.");
}
