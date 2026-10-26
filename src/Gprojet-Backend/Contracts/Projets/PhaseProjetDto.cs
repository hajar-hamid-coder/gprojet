namespace Gprojet.Backend.Contracts.Projets;

/// <summary>Phase d'un projet, telle qu'instanciée depuis le modèle du type.</summary>
public sealed record PhaseProjetDto(
    Guid Id,
    short Ordre,
    string Nom,
    string? Objectif,
    string? CriteresEntree,
    string? CriteresSortie,
    ModeEnchainementPhase ModeEnchainement,
    decimal? PctMinChevauchement);
