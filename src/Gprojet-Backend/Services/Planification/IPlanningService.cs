using Gprojet.Backend.Entities.Projets;
using Gprojet.Backend.Services.Planification.Evenements;

namespace Gprojet.Backend.Services.Planification;

/// <summary>
/// Planning du projet par la méthode du chemin critique (H-099, <see cref="MoteurCpm"/>) : écrit sur les tâches suivies les dates
/// prévues, les marges (jours ouvrés) et la criticité. Origine : date de début prévue du projet (à défaut, réelle). Durée d'une tâche :
/// charge estimée / <c>temps.heures_par_jour</c>, consommée au rythme de la capacité de son responsable (capacité hebdomadaire / heures
/// de la semaine ouvrée) hors week-ends, fériés et absences ; sans charge = jalon. Date réelle de début (et de fin) = imposée.
/// Délais des liens arrondis au jour ouvré entier. Rien n'est enregistré ici (l'appelant valide l'unité de travail).
/// </summary>
public interface IPlanningService
{
    /// <summary>Recalcul demandé : écriture des tâches requise (403 / 422) ; projet sans date de début : 422.</summary>
    Task<FinProjetGlissee?> RecalculerAsync(Projet projet, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    /// <summary>
    /// Recalcul en cascade après une écriture déjà autorisée (tâche, dépendance, démarrage) ; sans effet si le projet n'a pas de date de
    /// début. Renvoie l'événement à publier une fois la transaction validée si la fin prévue du projet recule.
    /// </summary>
    Task<FinProjetGlissee?> AppliquerAsync(Projet projet, Guid acteurId, CancellationToken ct = default);
}
