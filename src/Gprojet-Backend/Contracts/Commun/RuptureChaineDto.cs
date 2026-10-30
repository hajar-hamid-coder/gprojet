namespace Gprojet.Backend.Contracts.Commun;

/// <summary>Première rupture : identifiant et position (1-based) de la ligne, empreinte attendue (null si la ligne devait être la première) et trouvée.</summary>
public sealed record RuptureChaineDto(long LigneId, long Position, string? EmpreinteAttendue, string EmpreinteTrouvee);
