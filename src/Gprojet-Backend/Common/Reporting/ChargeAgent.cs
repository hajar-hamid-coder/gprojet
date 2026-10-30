namespace Gprojet.Backend.Common.Reporting;

/// <summary>Charge d'un agent actif du périmètre : reste à faire (heures) de ses tâches non terminées, face à sa capacité hebdomadaire.</summary>
public sealed record ChargeAgent(Guid AgentId, string AgentNom, decimal CapaciteHebdoH, int NbTaches, decimal ResteH);
