namespace Gprojet.Backend.Contracts.Projets;

/// <summary>Liste complète des identifiants des modèles du type, dans le nouvel ordre.</summary>
public sealed record ReordonnerModelesPhasesDto(IReadOnlyList<Guid> Ids);
