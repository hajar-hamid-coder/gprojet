using FluentValidation;

namespace Gprojet.Backend.Contracts.Cadrage;

public sealed class SaisieScoringIdeeDtoValidator : AbstractValidator<SaisieScoringIdeeDto>
{
    public static readonly IReadOnlyList<decimal> ImpactsAutorises = [0.25m, 0.5m, 1m, 2m, 3m];

    public SaisieScoringIdeeDtoValidator()
    {
        RuleFor(x => x.Reach).GreaterThanOrEqualTo(0).When(x => x.Reach is not null);
        RuleFor(x => x.Impact).Must(i => ImpactsAutorises.Contains(i!.Value)).When(x => x.Impact is not null)
            .WithMessage("L'impact doit valoir 0,25, 0,5, 1, 2 ou 3.");
        RuleFor(x => x.Confiance).InclusiveBetween(0m, 1m).When(x => x.Confiance is not null);
        RuleFor(x => x.Valeur).InclusiveBetween((short)1, (short)5).When(x => x.Valeur is not null);
        RuleFor(x => x.Effort).InclusiveBetween((short)1, (short)5).When(x => x.Effort is not null);
    }
}
