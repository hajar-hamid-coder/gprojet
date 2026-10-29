namespace Gprojet.Backend.Contracts.Temps;

/// <summary><c>Id</c> est nul tant que la feuille de la semaine n'a pas été créée (première saisie).</summary>
public sealed record FeuilleTempsDto(
    Guid? Id,
    DateOnly SemaineDebut,
    StatutDeFeuilleTemps Statut,
    string? MotifRejet,
    IReadOnlyList<SaisieTempsDto> Saisies);
