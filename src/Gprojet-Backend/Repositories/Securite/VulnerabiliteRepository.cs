using Gprojet.Backend.Entities.Securite;
using Microsoft.EntityFrameworkCore;

namespace Gprojet.Backend.Repositories.Securite;

internal sealed class VulnerabiliteRepository(GpDbContext db) : IVulnerabiliteRepository
{
    public async Task<IReadOnlyList<Vulnerabilite>> ListerAsync(Guid projetId, CancellationToken ct = default) =>
        await db.Set<Vulnerabilite>().AsNoTracking().Where(v => v.ProjetId == projetId)
            .OrderBy(v => v.EcheanceCorrection == null).ThenBy(v => v.EcheanceCorrection).ThenByDescending(v => v.CvssScore).ToListAsync(ct);

    public async Task<HashSet<string>> EmpreintesAsync(Guid projetId, CancellationToken ct = default) =>
        [.. await db.Set<Vulnerabilite>().AsNoTracking().Where(v => v.ProjetId == projetId && v.Empreinte != null).Select(v => v.Empreinte!).ToListAsync(ct)];

    public void Ajouter(Vulnerabilite vulnerabilite) => db.Set<Vulnerabilite>().Add(vulnerabilite);
}
