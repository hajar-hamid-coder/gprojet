using FluentValidation;

namespace Gprojet.Backend.Contracts.Securite;

public sealed class SaisieMenaceDtoValidator : AbstractValidator<SaisieMenaceDto>
{
    public SaisieMenaceDtoValidator()
    {
        RuleFor(x => x.Titre).NotEmpty().MaximumLength(250);
        RuleFor(x => x.Description).MaximumLength(LimitesSecurite.TexteMax);
        RuleFor(x => x.CategorieStride).IsInEnum();
        RuleFor(x => x.Statut).IsInEnum();
        RuleFor(x => x.ElementCible).MaximumLength(250);
        RuleFor(x => x.ContreMesure).MaximumLength(LimitesSecurite.TexteMax);
        RuleFor(x => x.Probabilite).InclusiveBetween((short)1, (short)5).When(x => x.Probabilite is not null);
        RuleFor(x => x.Impact).InclusiveBetween((short)1, (short)5).When(x => x.Impact is not null);
    }
}
