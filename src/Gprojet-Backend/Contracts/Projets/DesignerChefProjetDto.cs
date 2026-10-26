namespace Gprojet.Backend.Contracts.Projets;

/// <summary>Agent à désigner chef de projet : il doit déjà être membre (hors observateur).</summary>
public sealed record DesignerChefProjetDto(Guid AgentId);
