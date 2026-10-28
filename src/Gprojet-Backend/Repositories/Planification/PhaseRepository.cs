using Gprojet.Backend.Entities.Planification;
using Microsoft.EntityFrameworkCore;

namespace Gprojet.Backend.Repositories.Planification;

internal sealed class PhaseRepository(GpDbContext db) : RepositoryBase<Phase>(db), IPhaseRepository
{
    public async Task<IReadOnlyList<Phase>> ListerAsync(Guid projetId, CancellationToken ct = default) =>
        await Db.Set<Phase>().Include(p => p.Livrables).AsSplitQuery().AsNoTracking()
            .Where(p => p.ProjetId == projetId).OrderBy(p => p.Ordre).ThenBy(p => p.Id).ToListAsync(ct);

    public Task<List<Phase>> ListerSuiviesAsync(Guid projetId, CancellationToken ct = default) =>
        Db.Set<Phase>().Where(p => p.ProjetId == projetId).OrderBy(p => p.Ordre).ThenBy(p => p.Id).ToListAsync(ct);

    public Task<Phase?> ObtenirAsync(Guid projetId, Guid phaseId, CancellationToken ct = default) =>
        Db.Set<Phase>().Include(p => p.Livrables).FirstOrDefaultAsync(p => p.Id == phaseId && p.ProjetId == projetId, ct);

    public Task<bool> ATachesAsync(Guid phaseId, CancellationToken ct = default) =>
        Db.Set<Tache>().AnyAsync(t => t.PhaseId == phaseId, ct);

    public void AjouterLivrable(Livrable livrable) => Db.Set<Livrable>().Add(livrable);

    public void SupprimerLivrable(Livrable livrable) => Db.Set<Livrable>().Remove(livrable);

    public void AppliquerVersionAttendue(Phase phase, uint version) =>
        Db.Entry(phase).Property(e => e.VersionLigne).OriginalValue = version;

    public void AppliquerVersionAttendue(Livrable livrable, uint version) =>
        Db.Entry(livrable).Property(e => e.VersionLigne).OriginalValue = version;
}
