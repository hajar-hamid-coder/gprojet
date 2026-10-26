namespace Gprojet.Backend.Contracts.Projets;

public sealed record ModelePhaseDto(
    Guid Id,
    Guid TypeProjetId,
    short Ordre,
    string Nom,
    string? Objectif,
    string? CriteresEntree,
    string? CriteresSortie,
    ModeEnchainementPhase ModeEnchainement,
    decimal? PctMinChevauchement,
    uint Version);
