namespace Gprojet.Backend.Contracts.Planification;

/// <summary>
/// Un jour ouvré du sprint, en points : <see cref="Portee"/> (tout ce qui est embarqué ce jour-là), répartie en à faire, en cours et terminé
/// (diagramme de flux cumulé) ; <see cref="Restant"/> = à faire + en cours (burndown), <see cref="Termine"/> (burnup) ; <see cref="Ideal"/> = ligne idéale.
/// Les mesures sont vides pour les jours à venir.
/// </summary>
public sealed record JourSprintDto(DateOnly Jour, decimal Ideal, decimal? Portee, decimal? AFaire, decimal? EnCours, decimal? Termine, decimal? Restant);
