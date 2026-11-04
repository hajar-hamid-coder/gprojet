using FluentValidation;

namespace Gprojet.Backend.Contracts.Generation;

public sealed class ApplicationRegenerationDtoValidator : AbstractValidator<ApplicationRegenerationDto>
{
    public const int CheminsMax = 10_000;

    public ApplicationRegenerationDtoValidator()
    {
        RuleFor(x => x.CheminsConfirmes).NotNull().Must(c => c.Count <= CheminsMax).WithMessage($"{CheminsMax} chemins confirmés au plus.");
        RuleForEach(x => x.CheminsConfirmes).NotEmpty().MaximumLength(260);
    }
}
