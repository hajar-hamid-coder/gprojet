namespace Gprojet.Backend.Common;

/// <summary>Projection de lecture d'une feuille SOUMISE (file de validation).</summary>
public sealed record FeuilleAValider(Guid Id, Guid AgentId, string AgentNom, DateOnly SemaineDebut, DateTimeOffset? DateSoumission, Guid? ValideurId, decimal TotalH);
