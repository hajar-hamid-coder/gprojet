using FluentValidation;

namespace Gprojet.Backend.Contracts.Qualite;

public sealed class SaisieCasTestDtoValidator : AbstractValidator<SaisieCasTestDto>
{
    public SaisieCasTestDtoValidator()
    {
        RuleFor(x => x.Titre).NotEmpty().MaximumLength(LimitesQualite.CasTitreMax);
        RuleFor(x => x.Preconditions).MaximumLength(LimitesQualite.TexteMax);
        RuleFor(x => x.Etapes).MaximumLength(LimitesQualite.TexteMax);
        RuleFor(x => x.ResultatAttendu).MaximumLength(LimitesQualite.TexteMax);
        RuleFor(x => x.Priorite).IsInEnum();
        RuleFor(x => x.TypeCas).IsInEnum();
        RuleFor(x => x.Statut).IsInEnum();
        RuleFor(x => x.NomAutomatise).MaximumLength(LimitesQualite.NomAutomatiseMax);
        RuleFor(x => x.NomAutomatise).NotEmpty().When(x => x.TypeCas == TypeDeCasTest.Automatise).WithMessage("Un cas automatisé exige le nom du test (classname.name).");
    }
}
