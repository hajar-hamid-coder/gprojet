using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Planification;
using Gprojet.Backend.Entities.Projets;
using Gprojet.Backend.Entities.Temps;
using Microsoft.EntityFrameworkCore;

namespace Gprojet.Backend.Repositories.Planification;

internal sealed class TacheRepository(GpDbContext db) : RepositoryBase<Tache>(db), ITacheRepository
{
    public async Task<IReadOnlyList<Tache>> ListerAsync(Guid projetId, CancellationToken ct = default) =>
        await Db.Set<Tache>().AsNoTracking().Where(t => t.ProjetId == projetId)
            .OrderBy(t => t.Phase.Ordre).ThenBy(t => t.Ordre).ThenBy(t => t.Id).ToListAsync(ct);

    public Task<List<Tache>> ListerSuiviesDeLaPhaseAsync(Guid phaseId, CancellationToken ct = default) =>
        Db.Set<Tache>().Include(t => t.Phase).Where(t => t.PhaseId == phaseId).OrderBy(t => t.Ordre).ThenBy(t => t.Id).ToListAsync(ct);

    public Task<List<Tache>> ListerSuiviesDuProjetAsync(Guid projetId, CancellationToken ct = default) =>
        Db.Set<Tache>().Include(t => t.Phase).Where(t => t.ProjetId == projetId).ToListAsync(ct);

    public async Task<IReadOnlyList<Tache>> ListerAFaireDuResponsableAsync(Guid agentId, Perimetre perimetre, CancellationToken ct = default) =>
        await Db.Set<Tache>().AsNoTracking().DansPerimetre(perimetre).Include(t => t.Projet)
            .Where(t => t.ResponsableId == agentId && t.Statut.Categorie == CategorieStatut.AFaire && t.Projet.Statut == StatutProjet.EnCours)
            .ToListAsync(ct);

    public async Task<HashSet<Guid>> ListerIdsTermineesAsync(Guid projetId, CancellationToken ct = default) =>
        [.. await Db.Set<Tache>().AsNoTracking().Where(t => t.ProjetId == projetId && t.Statut.Categorie == CategorieStatut.Termine).Select(t => t.Id).ToListAsync(ct)];

    public Task<List<Tache>> ListerPourPlanningAsync(Guid projetId, CancellationToken ct = default) =>
        Db.Set<Tache>().Include(t => t.Responsable).Where(t => t.ProjetId == projetId).OrderBy(t => t.CodeWbs).ThenBy(t => t.Id).ToListAsync(ct);

    public Task<Tache?> ObtenirAsync(Guid projetId, Guid tacheId, CancellationToken ct = default) =>
        Db.Set<Tache>().Include(t => t.Phase).FirstOrDefaultAsync(t => t.Id == tacheId && t.ProjetId == projetId, ct);

    public async Task<bool> EstReferenceeAsync(Guid tacheId, CancellationToken ct = default) =>
        await Db.Set<Ticket>().AnyAsync(t => t.TacheId == tacheId, ct)
        || await Db.Set<SaisieTemps>().AnyAsync(s => s.TacheId == tacheId, ct)
        || await Db.Set<DependanceTache>().AnyAsync(d => d.PredecesseurId == tacheId || d.SuccesseurId == tacheId, ct);

    public async Task<Guid?> StatutInitialIdAsync(CancellationToken ct = default) =>
        await Db.Set<StatutWorkflow>().AsNoTracking()
            .Where(s => s.EstInitial && s.Workflow.EstDefaut && s.Workflow.TypeElement == TypeElementWorkflow.Tache)
            .Select(s => (Guid?)s.Id).FirstOrDefaultAsync(ct);

    public void AppliquerVersionAttendue(Tache tache, uint version) =>
        Db.Entry(tache).Property(e => e.VersionLigne).OriginalValue = version;
}
