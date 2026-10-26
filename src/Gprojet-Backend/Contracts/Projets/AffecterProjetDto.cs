namespace Gprojet.Backend.Contracts.Projets;

/// <summary>Affectation du projet à une sous-entité directe de l'entité qui le détient, avec la note d'affectation.</summary>
public sealed record AffecterProjetDto(
    Guid EntiteCibleId,
    string? Instructions = null,
    DateOnly? EcheanceSouhaitee = null,
    decimal? ChargePrevueJh = null);
