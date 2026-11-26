namespace Gprojet.Backend.Contracts.Qualite;

/// <summary>Anomalie de recette ouverte depuis un échec : tâche d'accueil du ticket obligatoire (titre et description par défaut déduits du cas).</summary>
public sealed record CreerAnomalieDto(Guid TacheId, string? Titre = null, string? Description = null);
