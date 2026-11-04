using FluentValidation;

namespace Gprojet.Backend.Contracts.Generation;

public sealed class SaisieTemplateGenerationDtoValidator : AbstractValidator<SaisieTemplateGenerationDto>
{
    /// <summary>Même borne que le bac à sable du moteur (caractères).</summary>
    public const int ContenuMax = 256 * 1024;

    public SaisieTemplateGenerationDtoValidator()
    {
        RuleFor(x => x.CheminSortie).NotEmpty().MaximumLength(300);
        RuleFor(x => x.Contenu).NotEmpty().MaximumLength(ContenuMax);
    }
}
