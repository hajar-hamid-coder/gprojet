using Gprojet.Backend.Contracts.Projets;

namespace Gprojet.Backend.Contracts.Reporting;

/// <summary>Ticket assigné à l'agent.</summary>
public sealed record MonTicketDto(
    Guid TicketId,
    Guid ProjetId,
    string ProjetCode,
    string Numero,
    string Titre,
    PrioriteProjet Priorite,
    bool EstBloquant,
    string Statut,
    DateOnly? DateEcheance);
