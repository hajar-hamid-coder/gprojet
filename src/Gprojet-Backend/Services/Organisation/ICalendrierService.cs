using Gprojet.Backend.Entities.Organisation;

namespace Gprojet.Backend.Services.Organisation;

/// <summary>Calendrier de travail : jours fériés et nombre de jours ouvrés d'un agent (utilisé par le CPM et le plan de charge).</summary>
public interface ICalendrierService
{
    /// <summary>
    /// Jours ouvrés de l'agent sur [debut, fin] (bornes incluses) : hors jours de week-end (paramètre <c>temps.jours_ouvres</c>),
    /// hors jours fériés, une demi-journée d'absence comptant 0,5 et toute autre absence 0.
    /// </summary>
    /// <exception cref="Common.RequeteInvalideException">La fin précède le début.</exception>
    Task<decimal> JoursOuvresAsync(Guid agentId, DateOnly debut, DateOnly fin, CancellationToken ct = default);

    /// <exception cref="Common.ConflitException">La date est déjà un jour férié.</exception>
    Task<JourFerie> DefinirJourFerieAsync(DateOnly jourFerie, string libelle, CancellationToken ct = default);
}
