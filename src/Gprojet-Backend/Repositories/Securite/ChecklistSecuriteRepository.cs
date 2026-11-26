using Gprojet.Backend.Entities.Commun;
using Gprojet.Backend.Entities.Securite;
using Microsoft.EntityFrameworkCore;

namespace Gprojet.Backend.Repositories.Securite;

internal sealed class ChecklistSecuriteRepository(GpDbContext db) : IChecklistSecuriteRepository
{
    public async Task<IReadOnlyList<ChecklistSecurite>> ListerAsync(Guid projetId, CancellationToken ct = default) =>
        await db.Set<ChecklistSecurite>().AsNoTracking().Include(c => c.Points.OrderBy(p => p.Ordre)).Where(c => c.ProjetId == projetId).OrderBy(c => c.Id).ToListAsync(ct);

    public async Task<IReadOnlyList<ChecklistSecurite>> ListerDePhaseAsync(Guid phaseId, CancellationToken ct = default) =>
        await db.Set<ChecklistSecurite>().AsNoTracking().Include(c => c.Points).Where(c => c.PhaseId == phaseId).ToListAsync(ct);

    public Task<ChecklistSecurite?> ObtenirAsync(Guid projetId, Guid checklistId, CancellationToken ct = default) =>
        db.Set<ChecklistSecurite>().Include(c => c.Points).FirstOrDefaultAsync(c => c.Id == checklistId && c.ProjetId == projetId, ct);

    public async Task<bool> ObligatoireAsync(CancellationToken ct = default)
    {
        var valeur = await db.Set<Parametre>().AsNoTracking().Where(p => p.Cle == "securite.checklist_obligatoire_phase").Select(p => p.Valeur).FirstOrDefaultAsync(ct);
        return bool.TryParse(valeur?.Trim(), out var oui) && oui;
    }

    public void Ajouter(ChecklistSecurite checklist) => db.Set<ChecklistSecurite>().Add(checklist);
}
