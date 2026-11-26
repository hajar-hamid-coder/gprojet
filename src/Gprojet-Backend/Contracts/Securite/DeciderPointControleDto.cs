namespace Gprojet.Backend.Contracts.Securite;

/// <summary>Verdict sur un point de contrôle ; un commentaire est exigé pour NON_CONFORME et NON_APPLICABLE.</summary>
public sealed record DeciderPointControleDto(StatutDePointControle Statut, string? Commentaire);
