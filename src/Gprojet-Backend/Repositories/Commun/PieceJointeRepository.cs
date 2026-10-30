using Gprojet.Backend.Entities.Commun;
using Microsoft.EntityFrameworkCore;

namespace Gprojet.Backend.Repositories.Commun;

internal sealed class PieceJointeRepository(GpDbContext db) : RepositoryBase<PieceJointe>(db), IPieceJointeRepository
{
    public async Task<IReadOnlyList<PieceJointe>> ListerAsync(string typeCible, Guid cibleId, CancellationToken ct = default) =>
        await Db.Set<PieceJointe>().Include(p => p.TeleversePar)
            .Where(p => p.TypeCible == typeCible && p.CibleId == cibleId)
            .OrderBy(p => p.CreeLe).ThenBy(p => p.Id)
            .ToListAsync(ct);

    public Task<PieceJointe?> ObtenirAsync(Guid id, CancellationToken ct = default) =>
        Db.Set<PieceJointe>().Include(p => p.TeleversePar).FirstOrDefaultAsync(p => p.Id == id, ct);
}
