using Gprojet.Backend.Contracts.Projets;

namespace Gprojet.Backend.Contracts.Planification;

/// <summary>Phase d'un projet avec ses livrables ; les ordres d'un projet sont toujours 1..n sans trou.</summary>
public sealed record PhaseDto(
    Guid Id,
    Guid ProjetId,
    string? Code,
    string Nom,
    string? Objectif,
    short Ordre,
    StatutDePhase Statut,
    ModeEnchainementPhase ModeEnchainement,
    decimal? PctMinChevauchement,
    string? CriteresEntree,
    string? CriteresSortie,
    DateOnly? DateDebutPrevue,
    DateOnly? DateFinPrevue,
    uint Version,
    IReadOnlyList<LivrableDto> Livrables);
