namespace Gprojet.Backend.Contracts.Temps;

/// <summary>Critères du plan de charge : période [Debut, Fin], niveau des lignes et entité racine facultative.</summary>
public sealed record DemandePlanChargeDto(DateOnly Debut, DateOnly Fin, NiveauDePlanCharge Niveau, Guid? EntiteId);
