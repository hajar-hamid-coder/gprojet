using FluentValidation;

namespace Gprojet.Backend.Contracts.Planification;

public sealed class SaisieVotePokerDtoValidator : AbstractValidator<SaisieVotePokerDto>
{
    public SaisieVotePokerDtoValidator() =>
        RuleFor(x => x.Valeur).Must(LimitesSprint.CartesPoker.Contains).WithMessage("La valeur doit être une carte du jeu (0, 0,5, 1, 2, 3, 5, 8, 13, 21, 34, 55, 89).");
}
