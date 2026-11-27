using Gprojet.Backend.Common.Evenements;
using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Entities.Commun;
using Gprojet.Backend.Services.Commun.Evenements;
using Gprojet.Backend.Services.Planification.Evenements;

namespace Gprojet.Backend.Orchestration.Commun;

/// <summary>Branche les événements du projet sur les webhooks sortants (tickets créés ou changés de statut, phases validées ou rejetées).</summary>
public sealed class WebhooksEvenementsHandler(IServiceProvider services) : IGestionnaireEvenement
{
    public Task TraiterAsync(IEvenementDomaine evenement, CancellationToken ct = default) => evenement switch
    {
        TicketCree e => Diffuser(EvenementWebhook.TicketCree, e.ProjetId, new { ticketId = e.TicketId }, ct),
        StatutElementModifie { TypeCible: TypeCibleCommentaire.Ticket } e => Diffuser(EvenementWebhook.TicketStatutModifie, e.ProjetId, new { ticketId = e.CibleId }, ct),
        PhaseValidee e => Diffuser(EvenementWebhook.PhaseValidee, e.ProjetId, new { phaseId = e.PhaseId, tour = e.Tour }, ct),
        PhaseRejetee e => Diffuser(EvenementWebhook.PhaseRejetee, e.ProjetId, new { phaseId = e.PhaseId, tour = e.Tour }, ct),
        _ => Task.CompletedTask,
    };

    // Résolu à l'usage, comme AutomatisationEvenementsHandler : évite tout cycle de DI avec le publicateur d'événements.
    private Task Diffuser(EvenementWebhook evenement, Guid projetId, object donnees, CancellationToken ct) =>
        ((WebhookOrchestrator)services.GetService(typeof(WebhookOrchestrator))!).DiffuserAsync(evenement, projetId, donnees, ct);
}
