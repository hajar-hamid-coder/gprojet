using FluentValidation;

namespace Gprojet.Backend.Contracts.Modelisation;

public sealed class SaisieDiagrammeDtoValidator : AbstractValidator<SaisieDiagrammeDto>
{
    public SaisieDiagrammeDtoValidator()
    {
        RuleFor(x => x.Type).Must(t => t is TypeDiagrammeDto.Mcd or TypeDiagrammeDto.Classes)
            .WithMessage("Seuls les diagrammes MCD et de classes sont édités ici.");
        RuleFor(x => x.Nom).NotEmpty().MaximumLength(150);
    }
}
