using Gprojet.Backend.Entities.Temps;
using Microsoft.EntityFrameworkCore;

namespace Gprojet.Backend.Repositories.Temps;

internal sealed class ChronometreRepository(GpDbContext db) : RepositoryBase<Chronometre>(db), IChronometreRepository
{
    public async Task VerrouillerAsync(Guid agentId, CancellationToken ct = default)
    {
        if (Db.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException("Le verrou de chronomètre n'a de sens que dans la transaction du cas d'usage (IUnitOfWork.ExecuterDansTransactionAsync).");
        }

        var cle = $"chronometre:{agentId}";
        await Db.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock(hashtextextended({cle}, 0))", ct);
    }

    public Task<Chronometre?> ObtenirActifAsync(Guid agentId, CancellationToken ct = default) =>
        Db.Set<Chronometre>().FirstOrDefaultAsync(c => c.AgentId == agentId, ct);
}
