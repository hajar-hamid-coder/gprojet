using Gprojet.Backend.Common.Evenements;
using Gprojet.Backend.Entities.Commun;
using Gprojet.Backend.Entities.Planification;
using Gprojet.Backend.Services.Commun.Evenements;
using Gprojet.Backend.Services.Planification.Evenements;

namespace Gprojet.Backend.Orchestration.Planification;

/// <summary>Branche les événements de tickets sur le moteur d'automatisation (déclencheurs TICKET_CREE et TICKET_STATUT_MODIFIE).</summary>
public sealed class AutomatisationEvenementsHandler(IServiceProvider services) : IGestionnaireEvenement
{
    public Task TraiterAsync(IEvenementDomaine evenement, CancellationToken ct = default) => evenement switch
    {
        TicketCree e => Moteur().DeclencherAsync(DeclencheurAutomatisation.TicketCree, e.ProjetId, e.TicketId, 0, e.ActeurId, ct),
        StatutElementModifie { TypeCible: TypeCibleCommentaire.Ticket } e =>
            Moteur().DeclencherAsync(DeclencheurAutomatisation.TicketStatutModifie, e.ProjetId, e.CibleId, e.Profondeur, e.ActeurId, ct),
        _ => Task.CompletedTask,
    };

    // Résolu à l'usage : l'orchestrateur publie lui-même des événements, donc dépend du publicateur qui dépend des gestionnaires (cycle DI).
    private AutomatisationOrchestrator Moteur() => (AutomatisationOrchestrator)services.GetService(typeof(AutomatisationOrchestrator))!;
}
