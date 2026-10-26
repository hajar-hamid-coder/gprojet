using Gprojet.Backend.Entities.Projets;
using Microsoft.EntityFrameworkCore;

namespace Gprojet.Backend.Repositories.Projets;

internal sealed class TypeProjetRepository(GpDbContext db) : RepositoryBase<TypeProjet>(db), ITypeProjetRepository
{
    public async Task<IReadOnlyList<TypeProjet>> ListerAsync(CancellationToken ct = default) =>
        await Db.Set<TypeProjet>().AsNoTracking().OrderBy(t => t.Libelle).ThenBy(t => t.Id).ToListAsync(ct);

    public Task<bool> CodeExisteAsync(string code, CancellationToken ct = default) =>
        Db.Set<TypeProjet>().AnyAsync(t => t.Code == code, ct);

    public Task<bool> EstUtiliseAsync(Guid id, CancellationToken ct = default) =>
        Db.Set<Projet>().AnyAsync(p => p.TypeProjetId == id, ct);

    public async Task<IReadOnlyList<ModelePhase>> ListerModelesAsync(Guid typeId, CancellationToken ct = default) =>
        await Db.Set<ModelePhase>().Where(m => m.TypeProjetId == typeId).OrderBy(m => m.Ordre).ToListAsync(ct);

    public Task<ModelePhase?> GetModeleAsync(Guid typeId, Guid modeleId, CancellationToken ct = default) =>
        Db.Set<ModelePhase>().FirstOrDefaultAsync(m => m.Id == modeleId && m.TypeProjetId == typeId, ct);

    public void AjouterModele(ModelePhase modele) => Db.Set<ModelePhase>().Add(modele);

    public void SupprimerModele(ModelePhase modele) => Db.Set<ModelePhase>().Remove(modele);

    public void AppliquerVersionAttendue(TypeProjet type, uint version) =>
        Db.Entry(type).Property(e => e.VersionLigne).OriginalValue = version;

    public void AppliquerVersionAttendue(ModelePhase modele, uint version) =>
        Db.Entry(modele).Property(e => e.VersionLigne).OriginalValue = version;
}
