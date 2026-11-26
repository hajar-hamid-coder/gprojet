using FluentValidation;

namespace Gprojet.Backend.Contracts.Wiki;

public sealed class SaisiePageWikiDtoValidator : AbstractValidator<SaisiePageWikiDto>
{
    public SaisiePageWikiDtoValidator()
    {
        RuleFor(x => x.Titre).NotEmpty().MaximumLength(LimitesWiki.TitreMax);
        RuleFor(x => x.Contenu).MaximumLength(LimitesWiki.ContenuMax);
        RuleFor(x => x.Commentaire).MaximumLength(LimitesWiki.CommentaireMax);
        RuleFor(x => x.Ordre).GreaterThanOrEqualTo(0);
    }
}
