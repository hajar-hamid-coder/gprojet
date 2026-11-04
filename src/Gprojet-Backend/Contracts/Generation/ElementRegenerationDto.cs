namespace Gprojet.Backend.Contracts.Generation;

/// <summary>Fichier du plan de régénération (chemin relatif au dépôt généré) et son diff unifié s'il serait écrit ou supprimé.</summary>
public sealed record ElementRegenerationDto(string Chemin, StatutRegenerationDto Statut, string? Diff);
