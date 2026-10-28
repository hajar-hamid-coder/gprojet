namespace Gprojet.Backend.Contracts.Planification;

/// <summary>Dérogation à l'ordre des tâches : démarrage de <see cref="TacheId"/> avant que <see cref="PredecesseurId"/> soit prêt.</summary>
public sealed record DerogationDto(
    Guid Id,
    Guid TacheId,
    Guid PredecesseurId,
    Guid AgentId,
    string Justification,
    DateTimeOffset DateDerogation);
