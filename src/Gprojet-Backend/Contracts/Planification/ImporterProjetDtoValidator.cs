using FluentValidation;

namespace Gprojet.Backend.Contracts.Planification;

public sealed class ImporterProjetDtoValidator : AbstractValidator<ImporterProjetDto>
{
    public ImporterProjetDtoValidator()
    {
        RuleFor(x => x.Format).IsInEnum();
        RuleFor(x => x.NomFichier).NotEmpty().MaximumLength(255);
        RuleFor(x => x.ContenuBase64).NotEmpty().MaximumLength(LimitesImport.Base64Max);
        RuleFor(x => x.PhaseId).NotEmpty();
        RuleFor(x => x.Colonnes).Must(c => c is null || c.Count <= LimitesImport.ColonnesMax).WithMessage("Trop de colonnes mappées.");
        RuleFor(x => x.Statuts).Must(c => c is null || c.Count <= LimitesImport.ElementsMax).WithMessage("Trop de statuts mappés.");
        RuleFor(x => x.TypesTickets).Must(c => c is null || c.Count <= 100).WithMessage("Trop de types.");
    }
}
