namespace Gprojet.Backend.Common;

/// <summary>Agent actif du plan de charge : entité de rattachement actuelle et capacité hebdomadaire saisie (0 = non renseignée).</summary>
public sealed record AgentPlanCharge(Guid Id, string Nom, Guid EntiteId, decimal CapaciteHebdoH);
