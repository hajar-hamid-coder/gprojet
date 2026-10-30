using FluentValidation;

namespace Gprojet.Backend.Contracts.Commun;

public sealed class TeleversementPieceJointeDtoValidator : AbstractValidator<TeleversementPieceJointeDto>
{
    public TeleversementPieceJointeDtoValidator()
    {
        RuleFor(x => x.TypeCible).IsInEnum().WithMessage("Type d'élément inconnu.");
        RuleFor(x => x.CibleId).NotEmpty().WithMessage("L'élément est obligatoire.");
        RuleFor(x => x.NomFichier).NotEmpty().MaximumLength(255).WithMessage("Le nom du fichier est obligatoire (255 caractères maximum).");
    }
}
