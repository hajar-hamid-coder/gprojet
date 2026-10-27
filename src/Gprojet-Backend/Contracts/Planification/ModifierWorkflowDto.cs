namespace Gprojet.Backend.Contracts.Planification;

/// <summary>Le code et le type d'élément sont immuables.</summary>
public sealed record ModifierWorkflowDto(string Libelle, bool EstDefaut, uint Version);
