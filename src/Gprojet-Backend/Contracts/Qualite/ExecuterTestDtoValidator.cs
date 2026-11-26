using FluentValidation;

namespace Gprojet.Backend.Contracts.Qualite;

public sealed class ExecuterTestDtoValidator : AbstractValidator<ExecuterTestDto>
{
    public ExecuterTestDtoValidator()
    {
        RuleFor(x => x.Statut).IsInEnum().NotEqual(StatutDExecutionTest.NonExecute).WithMessage("Choisissez un résultat.");
        RuleFor(x => x.Commentaire).MaximumLength(LimitesQualite.TexteMax);
        RuleFor(x => x.EtapeEnEchec).GreaterThan((short)0).When(x => x.EtapeEnEchec is not null);
        RuleFor(x => x.EtapeEnEchec).Null().When(x => x.Statut != StatutDExecutionTest.Echec).WithMessage("L'étape en échec n'a de sens que pour un échec.");
        RuleFor(x => x.DureeMs).GreaterThanOrEqualTo(0).When(x => x.DureeMs is not null);
    }
}
