using FluentValidation;

namespace Gprojet.Backend.Contracts.Commun;

public sealed class ModifierCommentaireDtoValidator : AbstractValidator<ModifierCommentaireDto>
{
    public ModifierCommentaireDtoValidator()
    {
        RuleFor(x => x.Contenu).NotEmpty().MaximumLength(5000);
    }
}
