using Gprojet.Backend.Entities.Exigences;
using Microsoft.EntityFrameworkCore;

namespace Gprojet.Backend.Repositories.Exigences;

internal sealed class ExigenceRepository(GpDbContext db) : RepositoryBase<Exigence>(db), IExigenceRepository
{
    public async Task<IReadOnlyList<Exigence>> ListerAsync(Guid projetId, CancellationToken ct = default) =>
        await Db.Set<Exigence>().AsNoTracking().Where(e => e.ProjetId == projetId).OrderBy(e => e.Numero).ToListAsync(ct);

    public Task<bool> ExisteParPostItAsync(Guid postItId, CancellationToken ct = default) =>
        Db.Set<Exigence>().AnyAsync(e => e.PostItId == postItId, ct);

    public Task<bool> ExisteParIdeeAsync(Guid ideeId, CancellationToken ct = default) =>
        Db.Set<Exigence>().AnyAsync(e => e.IdeeId == ideeId, ct);

    public async Task<IReadOnlyDictionary<Guid, int>> NumerosParPostItAsync(Guid sessionId, CancellationToken ct = default) =>
        await Db.Set<Exigence>().AsNoTracking().Where(e => e.PostIt!.SessionId == sessionId)
            .ToDictionaryAsync(e => e.PostItId!.Value, e => e.Numero, ct);

    public Task<int?> NumeroDuPostItAsync(Guid postItId, CancellationToken ct = default) =>
        Db.Set<Exigence>().AsNoTracking().Where(e => e.PostItId == postItId).Select(e => (int?)e.Numero).FirstOrDefaultAsync(ct);

    public async Task VerrouillerAsync(Guid projetId, CancellationToken ct = default)
    {
        if (Db.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException("Le verrou doit être pris dans la transaction du cas d'usage (IUnitOfWork.ExecuterDansTransactionAsync).");
        }

        var cle = "EXG:" + projetId;
        await Db.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock(hashtext({cle}))", ct);
    }

    public async Task<int> ProchainNumeroAsync(Guid projetId, CancellationToken ct = default)
    {
        await VerrouillerAsync(projetId, ct); // réentrant dans la transaction
        return await Db.Database.SqlQuery<int>($"""SELECT COALESCE(MAX(numero), 0) + 1 AS "Value" FROM exigences.exigence WHERE projet_id = {projetId}""").SingleAsync(ct);
    }
}
