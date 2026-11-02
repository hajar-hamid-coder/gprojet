using FluentValidation;

namespace Gprojet.Backend.Contracts.Modelisation;

public sealed class SaisieDiagrammeDtoValidator : AbstractValidator<SaisieDiagrammeDto>
{
    public SaisieDiagrammeDtoValidator()
    {
        RuleFor(x => x.Type).Must(t => t != TypeDiagrammeDto.Mld)
            .WithMessage("Le MLD est dérivé du modèle : il ne se saisit pas ici.");
        RuleFor(x => x.Nom).NotEmpty().MaximumLength(150);

        // Frontière de confiance : texte borné, jamais interprété côté serveur.
        RuleFor(x => x.SourceTexte).MaximumLength(ReglesDiagramme.TailleMaxSource);
        RuleFor(x => x.Liens!).Must(l => l.Count <= ReglesDiagramme.MaxLiens && l.Select(c => (c.Type, c.Id)).Distinct().Count() == l.Count)
            .WithMessage($"Au plus {ReglesDiagramme.MaxLiens} liens, sans doublon.").When(x => x.Liens is not null);
        RuleForEach(x => x.Liens!).ChildRules(c => c.RuleFor(l => l.Id).NotEmpty()).When(x => x.Liens is not null);
        When(x => x.Type is TypeDiagrammeDto.Mcd or TypeDiagrammeDto.Classes, () =>
            RuleFor(x => x).Must(x => string.IsNullOrEmpty(x.SourceTexte) && x.Langage is null && (x.Liens is null || x.Liens.Count == 0))
                .WithMessage("Un diagramme MCD ou de classes n'a ni texte source ni lien."));
    }
}
