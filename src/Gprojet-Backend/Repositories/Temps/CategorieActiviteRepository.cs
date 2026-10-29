using Gprojet.Backend.Entities.Temps;
using Microsoft.EntityFrameworkCore;

namespace Gprojet.Backend.Repositories.Temps;

internal sealed class CategorieActiviteRepository(GpDbContext db) : RepositoryBase<CategorieActivite>(db), ICategorieActiviteRepository
{
    public async Task<IReadOnlyList<CategorieActivite>> ListerAsync(bool seulementActives, CancellationToken ct = default)
    {
        var requete = Db.Set<CategorieActivite>().AsNoTracking();
        if (seulementActives)
        {
            requete = requete.Where(c => c.Actif);
        }

        return await requete.OrderBy(c => c.Libelle).ThenBy(c => c.Id).ToListAsync(ct);
    }

    public Task<CategorieActivite?> ObtenirParCodeAsync(string code, CancellationToken ct = default) =>
        Db.Set<CategorieActivite>().FirstOrDefaultAsync(c => c.Code == code, ct);

    public Task<bool> CodeExisteAsync(string code, CancellationToken ct = default) =>
        Db.Set<CategorieActivite>().AnyAsync(c => c.Code == code, ct);

    public void AppliquerVersionAttendue(CategorieActivite categorie, uint version) =>
        Db.Entry(categorie).Property(e => e.VersionLigne).OriginalValue = version;
}
