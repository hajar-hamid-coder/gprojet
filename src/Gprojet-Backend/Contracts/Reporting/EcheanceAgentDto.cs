namespace Gprojet.Backend.Contracts.Reporting;

/// <summary>Échéance d'une tâche ou d'un ticket de l'agent (jours restants négatifs : dépassée).</summary>
public sealed record EcheanceAgentDto(bool EstTicket, Guid Id, Guid ProjetId, string ProjetCode, string Reference, string Libelle, DateOnly Date, int JoursRestants);
