namespace Gprojet.Backend.Contracts.Projets;

/// <summary>Création (<paramref name="Version"/> ignorée) et modification d'un modèle de phase ; <paramref name="PctMinChevauchement"/> est requis si et seulement si le mode est CHEVAUCHEMENT.</summary>
public sealed record DefinirModelePhaseDto(
    string Nom,
    string? Objectif,
    string? CriteresEntree,
    string? CriteresSortie,
    ModeEnchainementPhase ModeEnchainement,
    decimal? PctMinChevauchement,
    uint Version = 0);
