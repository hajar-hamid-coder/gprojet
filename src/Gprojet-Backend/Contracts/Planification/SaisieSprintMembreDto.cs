namespace Gprojet.Backend.Contracts.Planification;

/// <summary>Membre du sprint ; sans <see cref="DisponibiliteJh"/>, elle vaut les jours ouvrés du sprint moins les absences de l'agent.</summary>
public sealed record SaisieSprintMembreDto(Guid AgentId, decimal? DisponibiliteJh = null);
