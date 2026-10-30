namespace Gprojet.Backend.Common.Reporting;

/// <summary>Feuille de temps soumise d'un agent du périmètre, attente en jours calendaires depuis la soumission.</summary>
public sealed record FeuilleEnAttente(Guid FeuilleId, Guid AgentId, string AgentNom, DateOnly SemaineDebut, decimal TotalH, int JoursDAttente);
