namespace Gprojet.Backend.Contracts.Temps;

/// <summary>Période à verrouiller : les feuilles VALIDEE dont la semaine (lundi-dimanche) est entièrement comprise dans [Debut, Fin].</summary>
public sealed record VerrouillerPeriodeDto(DateOnly Debut, DateOnly Fin);
