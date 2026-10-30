namespace Gprojet.Backend.Contracts.Reporting;

/// <summary>Feuille de temps soumise, en attente de validation.</summary>
public sealed record FeuilleAValiderDto(Guid FeuilleId, string AgentNom, DateOnly SemaineDebut, decimal TotalH, int JoursDAttente);
