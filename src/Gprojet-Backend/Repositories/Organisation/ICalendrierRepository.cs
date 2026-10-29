using Gprojet.Backend.Entities.Organisation;

namespace Gprojet.Backend.Repositories.Organisation;

/// <summary>Repository de l'agrégat Calendrier : jours fériés et semaine ouvrée (paramètre <c>temps.jours_ouvres</c>).</summary>
public interface ICalendrierRepository
{
    Task<JourFerie?> GetByIdAsync(Guid id, CancellationToken ct = default);

    /// <summary>Jours fériés dans [debut, fin] (bornes incluses), par date.</summary>
    Task<IReadOnlyList<JourFerie>> ListerAsync(DateOnly debut, DateOnly fin, CancellationToken ct = default);

    Task<bool> DateExisteAsync(DateOnly jourFerie, CancellationToken ct = default);

    /// <summary>Jours ouvrés de la semaine (ISO : 1 = lundi … 7 = dimanche) ; lundi à vendredi si le paramètre est absent ou illisible.</summary>
    Task<IReadOnlyList<int>> ObtenirJoursSemaineOuvresAsync(CancellationToken ct = default);

    /// <summary>Heures d'un jour ouvré (paramètre <c>temps.heures_par_jour</c>) ; 8 si le paramètre est absent ou non positif.</summary>
    Task<decimal> ObtenirHeuresParJourAsync(CancellationToken ct = default);

    void Ajouter(JourFerie jour);

    void Supprimer(JourFerie jour);
}
