using Gprojet.Backend.Entities.Planification;
using Microsoft.EntityFrameworkCore;

namespace Gprojet.Backend.Repositories.Planification;

internal sealed class DependanceTacheRepository(GpDbContext db) : RepositoryBase<DependanceTache>(db), IDependanceTacheRepository
{
    public async Task<IReadOnlyList<DependanceTache>> ListerAsync(Guid projetId, CancellationToken ct = default) =>
        await Db.Set<DependanceTache>().AsNoTracking().Where(d => d.Successeur.ProjetId == projetId).OrderBy(d => d.Id).ToListAsync(ct);

    public Task<DependanceTache?> ObtenirAsync(Guid projetId, Guid dependanceId, CancellationToken ct = default) =>
        Db.Set<DependanceTache>().FirstOrDefaultAsync(d => d.Id == dependanceId && d.Successeur.ProjetId == projetId, ct);

    public Task<bool> ExisteAsync(Guid predecesseurId, Guid successeurId, Guid? sauf, CancellationToken ct = default) =>
        Db.Set<DependanceTache>().AnyAsync(d => d.PredecesseurId == predecesseurId && d.SuccesseurId == successeurId && d.Id != sauf, ct);

    public async Task<IReadOnlyList<DependanceTache>> ListerPredecesseursAsync(Guid successeurId, CancellationToken ct = default) =>
        await Db.Set<DependanceTache>().AsNoTracking().Include(d => d.Predecesseur).ThenInclude(t => t.Statut)
            .Where(d => d.SuccesseurId == successeurId).OrderBy(d => d.Predecesseur.CodeWbs).ToListAsync(ct);

    public async Task<IReadOnlyList<DependanceTache>> ListerPredecesseursDeAsync(IReadOnlyCollection<Guid> successeurIds, CancellationToken ct = default) =>
        await Db.Set<DependanceTache>().AsNoTracking().Include(d => d.Predecesseur).ThenInclude(t => t.Statut)
            .Where(d => successeurIds.Contains(d.SuccesseurId)).ToListAsync(ct);

    public async Task<IReadOnlyList<DerogationOrdre>> ListerDerogationsAsync(Guid tacheId, CancellationToken ct = default) =>
        await Db.Set<DerogationOrdre>().AsNoTracking().Where(d => d.TacheId == tacheId).OrderBy(d => d.DateDerogation).ThenBy(d => d.Id).ToListAsync(ct);

    public void AjouterDerogation(DerogationOrdre derogation) => Db.Set<DerogationOrdre>().Add(derogation);

    public void AppliquerVersionAttendue(DependanceTache dependance, uint version) =>
        Db.Entry(dependance).Property(e => e.VersionLigne).OriginalValue = version;
}
