using Gprojet.Backend.Contracts.Projets;

namespace Gprojet.Backend.Contracts.Reporting;

/// <summary>Ticket non terminé dont l'échéance est dépassée.</summary>
public sealed record TicketEnRetardDto(
    Guid TicketId,
    Guid ProjetId,
    string ProjetCode,
    string Numero,
    string Titre,
    PrioriteProjet Priorite,
    DateOnly DateEcheance,
    int JoursDeRetard,
    string? AssigneNom);
