using Gprojet.Backend.Contracts.Planification;

namespace Gprojet.Front.Models.Planification;

/// <summary>« Ma prochaine tâche » (null si aucune n'est prête) et « Mes tickets » ouverts, avec les statuts pour les libeller.</summary>
public sealed record MonTravail(MaTacheDto? Prochaine, IReadOnlyList<TicketDto> Tickets, IReadOnlyDictionary<Guid, StatutWorkflowDto> Statuts);
