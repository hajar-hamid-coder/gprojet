namespace Gprojet.Backend.Contracts.Reporting;

/// <summary>Reste à faire d'un agent (jours-homme) face à sa capacité hebdomadaire (jours-homme).</summary>
public sealed record ChargeAgentDto(Guid AgentId, string AgentNom, int NbTaches, decimal ResteJ, decimal CapaciteHebdoJ);
