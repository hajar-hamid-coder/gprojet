using Gprojet.Backend.Contracts.Planification;

namespace Gprojet.Front.Models.Planification;

/// <summary>« Ma journée » : tickets et tâche dont l'échéance est le jour, état de la saisie de temps, statuts pour les libeller.</summary>
public sealed record JourneeDuJour(
    DateOnly Jour,
    IReadOnlyList<TicketDto> Tickets,
    MaTacheDto? Tache,
    EtatTempsJour Temps,
    IReadOnlyDictionary<Guid, StatutWorkflowDto> Statuts);
