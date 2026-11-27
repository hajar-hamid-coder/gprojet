namespace Gprojet.Backend.Contracts.Planification;

/// <summary>Disponibilité d'un agent sur le sprint, en jours-homme.</summary>
public sealed record SprintMembreDto(Guid AgentId, decimal DisponibiliteJh);
