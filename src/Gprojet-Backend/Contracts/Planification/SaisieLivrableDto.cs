namespace Gprojet.Backend.Contracts.Planification;

/// <summary>Création ou modification d'un livrable (<see cref="Version"/> exigée à la modification).</summary>
public sealed record SaisieLivrableDto(
    string Libelle,
    string? Description = null,
    StatutDeLivrable Statut = StatutDeLivrable.AProduire,
    DateOnly? DatePrevue = null,
    DateOnly? DateLivraison = null,
    uint Version = 0);
