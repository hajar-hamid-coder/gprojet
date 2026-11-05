namespace Gprojet.Backend.Contracts.Gitlab;

/// <summary>Release d'un tag : notes générées depuis <paramref name="TagPrecedent"/>. <paramref name="Reference"/> (défaut main) sert à créer le tag s'il n'existe pas.</summary>
public sealed record CreerReleaseDto(string Tag, string TagPrecedent, string? Reference = null, Guid? PhaseId = null, string? Titre = null);
