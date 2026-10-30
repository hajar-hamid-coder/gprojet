using Gprojet.Backend.Entities.Projets;

namespace Gprojet.Backend.Common.Reporting;

/// <summary>Ticket non terminé dont l'échéance est passée à la date de référence.</summary>
public sealed record TicketEnRetard(
    Guid TicketId,
    Guid ProjetId,
    string ProjetCode,
    string Numero,
    string Titre,
    Priorite Priorite,
    DateOnly DateEcheance,
    int JoursDeRetard,
    string? AssigneNom);
