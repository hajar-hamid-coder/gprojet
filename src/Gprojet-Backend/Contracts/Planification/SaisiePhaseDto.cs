using Gprojet.Backend.Contracts.Projets;

namespace Gprojet.Backend.Contracts.Planification;

/// <summary>
/// Création (<see cref="Ordre"/> = position souhaitée, fin de liste si absent) ou modification (<see cref="Ordre"/> ignoré : voir
/// le déplacement ; <see cref="Version"/> exigée). CHEVAUCHEMENT exige <see cref="PctMinChevauchement"/>.
/// </summary>
public sealed record SaisiePhaseDto(
    string Nom,
    string? Code = null,
    string? Objectif = null,
    ModeEnchainementPhase ModeEnchainement = ModeEnchainementPhase.Sequentiel,
    decimal? PctMinChevauchement = null,
    string? CriteresEntree = null,
    string? CriteresSortie = null,
    DateOnly? DateDebutPrevue = null,
    DateOnly? DateFinPrevue = null,
    short? Ordre = null,
    uint Version = 0);
