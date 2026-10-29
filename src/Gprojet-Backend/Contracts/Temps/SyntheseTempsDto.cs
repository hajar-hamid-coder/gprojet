namespace Gprojet.Backend.Contracts.Temps;

/// <summary>Prévu, consommé (feuilles validées), reste à faire et écarts d'un projet ; <c>FinReprevue</c> absente sans vélocité mesurable.</summary>
public sealed record SyntheseTempsDto(
    LigneSyntheseDto Projet,
    IReadOnlyList<LigneSyntheseDto> Phases,
    IReadOnlyList<LigneSyntheseDto> Taches,
    DateOnly? FinReprevue,
    decimal SeuilPct);
