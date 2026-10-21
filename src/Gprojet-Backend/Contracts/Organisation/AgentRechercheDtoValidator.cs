using FluentValidation;

namespace Gprojet.Backend.Contracts.Organisation;

public sealed class AgentRechercheDtoValidator : AbstractValidator<AgentRechercheDto>
{
    public AgentRechercheDtoValidator()
    {
        RuleFor(x => x.Nom).MaximumLength(200);
        RuleFor(x => x.Matricule).MaximumLength(30);
        RuleFor(x => x.NiveauMin).InclusiveBetween((short)1, (short)5).When(x => x.NiveauMin is not null);
        RuleFor(x => x.CompetenceId).NotNull().When(x => x.NiveauMin is not null).WithMessage("Le niveau minimum exige une compétence.");
    }
}
