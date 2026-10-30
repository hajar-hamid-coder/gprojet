using Gprojet.Backend.Entities.Planification;

namespace Gprojet.Backend.Common.Reporting;

/// <summary>Ticket VULNERABILITE de sévérité CRITIQUE ou BLOQUANTE non terminé, d'un projet visible.</summary>
public sealed record VulnerabiliteCritique(
    Guid TicketId,
    Guid ProjetId,
    string ProjetCode,
    string Numero,
    string Titre,
    Severite Severite,
    string Statut,
    DateOnly? DateEcheance,
    string? AssigneNom);
