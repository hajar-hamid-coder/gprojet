using Gprojet.Backend.Entities.Projets;

namespace Gprojet.Backend.Services.Planification;

/// <summary>
/// Remontée d'avancement et de charge (H-103) : écrit sur les tâches suivies le reste à faire et l'avancement, sur les phases la charge
/// estimée et l'avancement, sur le projet (UPDATE direct) la charge estimée (jours-homme, heures / <c>temps.heures_par_jour</c>) et l'avancement. La charge
/// estimée saisie sur la tâche (entrée du CPM, PERT) n'est jamais réécrite. À appeler après avoir enregistré l'écriture du ticket ou de la
/// tâche (les agrégats lisent la base) ; rien n'est enregistré ici, l'appelant valide l'unité de travail.
/// </summary>
public interface IAvancementService
{
    Task RecalculerAsync(Projet projet, CancellationToken ct = default);
}
