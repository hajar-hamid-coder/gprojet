using Gprojet.Backend.Entities.Cadrage;
using Microsoft.EntityFrameworkCore;

namespace Gprojet.Backend.Repositories.Cadrage;

internal sealed class IdeeRepository(GpDbContext db) : RepositoryBase<Idee>(db), IIdeeRepository
{
    public async Task<IReadOnlyList<Idee>> ListerAsync(Guid projetId, CancellationToken ct = default) =>
        await Db.Set<Idee>().AsNoTracking().Include(i => i.Auteur).Where(i => i.ProjetId == projetId).OrderBy(i => i.Numero).ToListAsync(ct);

    public Task<Idee?> ObtenirAsync(Guid projetId, Guid ideeId, CancellationToken ct = default) =>
        Db.Set<Idee>().Include(i => i.Auteur).FirstOrDefaultAsync(i => i.Id == ideeId && i.ProjetId == projetId, ct);

    public async Task<int> ProchainNumeroAsync(Guid projetId, CancellationToken ct = default)
    {
        if (Db.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException("Le numéro doit être obtenu dans la transaction du cas d'usage (IUnitOfWork.ExecuterDansTransactionAsync).");
        }

        var cle = "IDE:" + projetId;
        await Db.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock(hashtext({cle}))", ct);
        // SQL brut : le filtre global est_supprime ne doit pas s'appliquer (ux_idee_numero compte les supprimées).
        return await Db.Database.SqlQuery<int>($"""SELECT COALESCE(MAX(numero), 0) + 1 AS "Value" FROM cadrage.idee WHERE projet_id = {projetId}""").SingleAsync(ct);
    }
}
