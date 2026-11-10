using Gprojet.Backend.Entities.Exigences;
using Microsoft.EntityFrameworkCore;

namespace Gprojet.Backend.Repositories.Exigences;

internal sealed class RegleGestionRepository(GpDbContext db) : RepositoryBase<RegleGestion>(db), IRegleGestionRepository
{
    public async Task<IReadOnlyList<RegleGestion>> ListerAsync(Guid projetId, CancellationToken ct = default) =>
        await Db.Set<RegleGestion>().AsNoTracking().Where(r => r.ProjetId == projetId).OrderBy(r => r.Numero).ToListAsync(ct);

    public Task<RegleGestion?> ObtenirAsync(Guid projetId, Guid regleId, CancellationToken ct = default) =>
        Db.Set<RegleGestion>().FirstOrDefaultAsync(r => r.Id == regleId && r.ProjetId == projetId, ct);

    public async Task<int> ProchainNumeroAsync(Guid projetId, CancellationToken ct = default)
    {
        await Numerotation.VerrouillerAsync(Db, "RG", projetId, ct);
        return await Db.Database.SqlQuery<int>($"""SELECT COALESCE(MAX(numero), 0) + 1 AS "Value" FROM exigences.regle_gestion WHERE projet_id = {projetId}""").SingleAsync(ct);
    }
}
