using FluentValidation;

namespace Gprojet.Backend.Contracts.Commun;

public sealed class SaisieCommentaireDtoValidator : AbstractValidator<SaisieCommentaireDto>
{
    public SaisieCommentaireDtoValidator()
    {
        RuleFor(x => x.TypeCible).IsInEnum();
        RuleFor(x => x.CibleId).NotEmpty();
        RuleFor(x => x.ParentId).NotEqual(Guid.Empty);
        RuleFor(x => x.Contenu).NotEmpty().MaximumLength(5000);
    }
}
