using Gprojet.Backend.Entities.Modelisation;
using Gprojet.Backend.Entities.Securite;
using Microsoft.EntityFrameworkCore;

namespace Gprojet.Backend.Repositories.Securite;

internal sealed class MenaceRepository(GpDbContext db) : IMenaceRepository
{
    public async Task<IReadOnlyList<Menace>> ListerAsync(Guid projetId, CancellationToken ct = default) =>
        await db.Set<Menace>().AsNoTracking().Where(m => m.ProjetId == projetId).OrderBy(m => m.Numero).ToListAsync(ct);

    public Task<Menace?> ObtenirAsync(Guid projetId, Guid menaceId, CancellationToken ct = default) =>
        db.Set<Menace>().FirstOrDefaultAsync(m => m.Id == menaceId && m.ProjetId == projetId, ct);

    public Task<bool> DiagrammeDuProjetAsync(Guid projetId, Guid diagrammeId, CancellationToken ct = default) =>
        db.Set<Diagramme>().AnyAsync(d => d.Id == diagrammeId && d.Modele.ProjetId == projetId, ct);

    // SQL brut : le filtre global est_supprime ne doit pas s'appliquer (l'index unique couvre aussi les menaces supprimées).
    public async Task<int> ProchainNumeroAsync(Guid projetId, CancellationToken ct = default)
    {
        await Numerotation.VerrouillerAsync(db, "MEN", projetId, ct);
        return await db.Database.SqlQueryRaw<int>("SELECT COALESCE(MAX(numero), 0) + 1 AS \"Value\" FROM securite.menace WHERE projet_id = {0}", projetId).SingleAsync(ct);
    }

    public void Ajouter(Menace menace) => db.Set<Menace>().Add(menace);
}
