namespace Gprojet.Backend.Services.Planification;

/// <summary>Mesures d'un jour ouvré d'un sprint (null pour un jour à venir) ; <see cref="Ideal"/> est toujours renseigné.</summary>
public sealed record JourSprint(DateOnly Jour, decimal Ideal, decimal? Portee, decimal? AFaire, decimal? EnCours, decimal? Termine)
{
    public decimal? Restant => AFaire + EnCours;
}
