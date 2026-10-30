namespace Gprojet.Backend.Common.Reporting;

/// <summary>Échéance d'une tâche ou d'un ticket de l'agent ; <paramref name="JoursRestants"/> est négatif quand elle est dépassée.</summary>
public sealed record EcheanceAgent(bool EstTicket, Guid Id, Guid ProjetId, string ProjetCode, string Reference, string Libelle, DateOnly Date, int JoursRestants);
