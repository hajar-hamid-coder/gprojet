using Gprojet.Backend.Entities.Deploiement;
using Microsoft.EntityFrameworkCore;

namespace Gprojet.Backend.Repositories.Deploiement;

internal sealed class EnvironnementRepository(GpDbContext db) : RepositoryBase<Environnement>(db), IEnvironnementRepository
{
    public async Task<IReadOnlyList<Environnement>> ListerAsync(Guid projetId, CancellationToken ct = default) =>
        await Db.Set<Environnement>().AsNoTracking().Include(e => e.Responsable)
            .Where(e => e.ProjetId == projetId).OrderBy(e => e.TypeEnvironnement).ToListAsync(ct);

    public Task<Environnement?> ObtenirAsync(Guid projetId, Guid environnementId, CancellationToken ct = default) =>
        Db.Set<Environnement>().FirstOrDefaultAsync(e => e.Id == environnementId && e.ProjetId == projetId, ct);

    public Task<bool> ExisteTypeAsync(Guid projetId, TypeEnvironnement type, Guid? sauf, CancellationToken ct = default) =>
        Db.Set<Environnement>().AnyAsync(e => e.ProjetId == projetId && e.TypeEnvironnement == type && e.Id != sauf, ct);

    public async Task<IReadOnlyList<Environnement>> ListerSondablesAsync(CancellationToken ct = default) =>
        await Db.Set<Environnement>().AsNoTracking().Where(e => e.Url != null).ToListAsync(ct);
}
