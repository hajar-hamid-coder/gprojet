using FluentValidation;

namespace Gprojet.Backend.Contracts.Planification;

public sealed class SaisieRegleAutomatisationDtoValidator : AbstractValidator<SaisieRegleAutomatisationDto>
{
    public SaisieRegleAutomatisationDtoValidator()
    {
        RuleFor(x => x.Nom).NotEmpty().MaximumLength(LimitesAutomatisation.NomMax);
        RuleFor(x => x.Declencheur).IsInEnum();
        RuleFor(x => x.SiPriorite).IsInEnum();
        RuleFor(x => x.SiJoursInactif).NotNull().InclusiveBetween(1, LimitesAutomatisation.JoursInactifMax)
            .When(x => x.Declencheur == DeclencheurDeRegle.TicketInactif);
        RuleFor(x => x.SiJoursInactif).Null().WithMessage("La durée d'inactivité ne vaut que pour le déclencheur TicketInactif.")
            .When(x => x.Declencheur != DeclencheurDeRegle.TicketInactif);
        RuleFor(x => x.Actions).NotEmpty().Must(a => a.Count <= LimitesAutomatisation.ActionsMax)
            .WithMessage($"Une règle a au plus {LimitesAutomatisation.ActionsMax} actions.");
        RuleForEach(x => x.Actions).ChildRules(a =>
        {
            a.RuleFor(x => x.Type).IsInEnum();
            a.RuleFor(x => x.Destinataire).IsInEnum();
            a.RuleFor(x => x).Must(x => (x.Type == ActionDeRegle.Assigner) == (x.AgentId is { } id && id != Guid.Empty)
                                        && (x.Type == ActionDeRegle.ChangerStatut) == (x.StatutId is { } s && s != Guid.Empty)
                                        && (x.Type == ActionDeRegle.Notifier) == (x.Destinataire is not null))
                .WithMessage("Chaque action porte le seul paramètre de son type : l'agent pour Assigner, le statut pour ChangerStatut, le destinataire pour Notifier.");
        });
    }
}
