using Gprojet.Backend.Entities.Planification;

namespace Gprojet.Backend.Repositories.Planification;

/// <summary>Repository de l'agrégat Baseline (la baseline et ses lignes). Le périmètre du projet est contrôlé en amont.</summary>
public interface IBaselineRepository
{
    /// <summary>Baselines du projet, de la plus récente à la plus ancienne (lecture seule).</summary>
    Task<IReadOnlyList<Baseline>> ListerAsync(Guid projetId, CancellationToken ct = default);

    Task<Baseline?> ObtenirAsync(Guid projetId, Guid baselineId, CancellationToken ct = default);

    /// <summary>Lignes de la baseline avec leur tâche (y compris supprimée depuis), par code WBS (lecture seule).</summary>
    Task<IReadOnlyList<BaselineTache>> ListerLignesAsync(Guid baselineId, CancellationToken ct = default);

    void Ajouter(Baseline baseline);
}
