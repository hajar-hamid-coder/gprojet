using Gprojet.Backend.Entities.Exigences;
using Microsoft.EntityFrameworkCore;

namespace Gprojet.Backend.Repositories.Exigences;

internal sealed class TermeGlossaireRepository(GpDbContext db) : RepositoryBase<TermeGlossaire>(db), ITermeGlossaireRepository
{
    public async Task<IReadOnlyList<TermeGlossaire>> ListerAsync(Guid projetId, CancellationToken ct = default) =>
        await Db.Set<TermeGlossaire>().AsNoTracking().Where(t => t.ProjetId == projetId).OrderBy(t => t.Terme).ToListAsync(ct);

    public Task<TermeGlossaire?> ObtenirAsync(Guid projetId, Guid termeId, CancellationToken ct = default) =>
        Db.Set<TermeGlossaire>().FirstOrDefaultAsync(t => t.Id == termeId && t.ProjetId == projetId, ct);

    public Task VerrouillerAsync(Guid projetId, CancellationToken ct = default) => Numerotation.VerrouillerAsync(Db, "GLO", projetId, ct);

    public Task<bool> ExisteAsync(Guid projetId, string terme, Guid? sauf, CancellationToken ct = default)
    {
        var exact = terme.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_"); // ILIKE sans joker = égalité insensible à la casse
        return Db.Set<TermeGlossaire>().AnyAsync(t => t.ProjetId == projetId && EF.Functions.ILike(t.Terme, exact, "\\") && (sauf == null || t.Id != sauf), ct);
    }
}
