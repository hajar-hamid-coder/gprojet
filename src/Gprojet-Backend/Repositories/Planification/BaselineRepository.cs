using Gprojet.Backend.Entities.Planification;
using Microsoft.EntityFrameworkCore;

namespace Gprojet.Backend.Repositories.Planification;

internal sealed class BaselineRepository(GpDbContext db) : RepositoryBase<Baseline>(db), IBaselineRepository
{
    public async Task<IReadOnlyList<Baseline>> ListerAsync(Guid projetId, CancellationToken ct = default) =>
        await Db.Set<Baseline>().AsNoTracking().Where(b => b.ProjetId == projetId).OrderByDescending(b => b.DateCreation).ThenByDescending(b => b.Id).ToListAsync(ct);

    public Task<Baseline?> ObtenirAsync(Guid projetId, Guid baselineId, CancellationToken ct = default) =>
        Db.Set<Baseline>().AsNoTracking().FirstOrDefaultAsync(b => b.Id == baselineId && b.ProjetId == projetId, ct);

    // Filtres globaux ignorés pour retrouver les tâches supprimées depuis la photo ; la suppression logique des lignes est filtrée à la main.
    public async Task<IReadOnlyList<BaselineTache>> ListerLignesAsync(Guid baselineId, CancellationToken ct = default) =>
        await Db.Set<BaselineTache>().IgnoreQueryFilters().AsNoTracking().Include(l => l.Tache)
            .Where(l => l.BaselineId == baselineId && !l.EstSupprime).OrderBy(l => l.Tache.CodeWbs).ThenBy(l => l.Id).ToListAsync(ct);
}
