using Gprojet.Backend.Entities;
using Gprojet.Backend.Entities.Modelisation;
using Microsoft.EntityFrameworkCore;

namespace Gprojet.Backend.Repositories.Modelisation;

internal sealed class DiagrammeRepository(GpDbContext db) : IDiagrammeRepository
{
    public void Ajouter(EntiteAuditable entite) => db.Add(entite);

    public void Supprimer(EntiteAuditable entite) => db.Remove(entite);

    public void AppliquerVersionAttendue(EntiteAuditable entite, uint version) =>
        db.Entry(entite).Property(e => e.VersionLigne).OriginalValue = version;

    public async Task<IReadOnlyList<Diagramme>> ListerAsync(Guid modeleId, CancellationToken ct = default) =>
        await db.Set<Diagramme>().Include(d => d.ElementDiagrammes).AsSplitQuery().AsNoTracking()
            .Where(d => d.ModeleId == modeleId).OrderBy(d => d.Type).ThenBy(d => d.Nom).ToListAsync(ct);

    public Task<Diagramme?> ObtenirAsync(Guid modeleId, Guid diagrammeId, CancellationToken ct = default) =>
        db.Set<Diagramme>().Include(d => d.ElementDiagrammes).AsSplitQuery()
            .FirstOrDefaultAsync(d => d.Id == diagrammeId && d.ModeleId == modeleId, ct);
}
