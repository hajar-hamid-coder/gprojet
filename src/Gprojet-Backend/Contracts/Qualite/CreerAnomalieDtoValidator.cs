using FluentValidation;

namespace Gprojet.Backend.Contracts.Qualite;

public sealed class CreerAnomalieDtoValidator : AbstractValidator<CreerAnomalieDto>
{
    public CreerAnomalieDtoValidator()
    {
        RuleFor(x => x.TacheId).NotEmpty();
        RuleFor(x => x.Titre).MaximumLength(LimitesQualite.TicketTitreMax);
        RuleFor(x => x.Description).MaximumLength(LimitesQualite.TexteMax);
    }
}
