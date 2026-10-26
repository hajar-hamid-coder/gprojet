namespace Gprojet.Backend.Contracts.Projets;

/// <summary>Réaffectation du projet à une autre sous-entité directe de la même source ; le motif est obligatoire.</summary>
public sealed record ReaffecterProjetDto(
    Guid EntiteCibleId,
    string Motif,
    string? Instructions = null,
    DateOnly? EcheanceSouhaitee = null,
    decimal? ChargePrevueJh = null);
