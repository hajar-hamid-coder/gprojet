using Gprojet.Backend.Entities.Projets;

namespace Gprojet.Backend.Common.Reporting;

/// <summary>Ticket non terminé assigné à l'agent courant.</summary>
public sealed record MonTicket(
    Guid TicketId,
    Guid ProjetId,
    string ProjetCode,
    string Numero,
    string Titre,
    Priorite Priorite,
    int Rang,
    bool EstBloquant,
    string Statut,
    DateOnly? DateEcheance);
