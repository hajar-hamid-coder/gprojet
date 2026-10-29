using Gprojet.Backend.Entities.Commun;
using Microsoft.EntityFrameworkCore;

namespace Gprojet.Backend.Repositories.Commun;

internal sealed class ParametreRepository(GpDbContext db) : RepositoryBase<Parametre>(db), IParametreRepository
{
    public Task<Parametre?> GetByCleAsync(string cle, CancellationToken ct = default) =>
        Db.Set<Parametre>().FirstOrDefaultAsync(p => p.Cle == cle, ct);
}
