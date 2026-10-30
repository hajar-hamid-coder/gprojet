namespace Gprojet.Backend.Entities.Commun;

/// <summary>Première ligne de <c>commun.historique</c> dont la chaîne d'empreintes est rompue (position 1-based dans l'ordre des id).</summary>
public sealed record RuptureChaine(long LigneId, long Position, string? EmpreinteAttendue, string EmpreinteTrouvee);
