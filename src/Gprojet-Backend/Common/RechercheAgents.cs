namespace Gprojet.Backend.Common;

/// <summary>Critères de recherche d'agents (tous optionnels, cumulatifs). <paramref name="EntiteId"/> : entité et descendantes.</summary>
public sealed record RechercheAgents(string? Nom, string? Matricule, Guid? EntiteId, Guid? CompetenceId, short? NiveauMin);
