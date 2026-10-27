using Gprojet.Backend.Entities.Planification;
using Microsoft.EntityFrameworkCore;

namespace Gprojet.Backend.Repositories.Planification;

internal sealed class WorkflowRepository(GpDbContext db) : RepositoryBase<Workflow>(db), IWorkflowRepository
{
    public Task<Workflow?> GetDetailAsync(Guid id, CancellationToken ct = default) =>
        Db.Set<Workflow>().Include(w => w.StatutWorkflows).Include(w => w.Transitions).AsSplitQuery().FirstOrDefaultAsync(w => w.Id == id, ct);

    public async Task<IReadOnlyList<Workflow>> ListerAsync(CancellationToken ct = default) =>
        await Db.Set<Workflow>().Include(w => w.StatutWorkflows).Include(w => w.Transitions).AsSplitQuery().AsNoTracking()
            .OrderBy(w => w.Code).ToListAsync(ct);

    public Task<bool> CodeExisteAsync(string code, CancellationToken ct = default) =>
        Db.Set<Workflow>().AnyAsync(w => w.Code == code, ct);

    public Task<Workflow?> GetDefautAsync(TypeElementWorkflow type, CancellationToken ct = default) =>
        Db.Set<Workflow>().FirstOrDefaultAsync(w => w.TypeElement == type && w.EstDefaut, ct);

    public async Task<bool> EstUtiliseAsync(Guid workflowId, CancellationToken ct = default) =>
        await Db.Set<TypeTicket>().AnyAsync(t => t.WorkflowId == workflowId, ct)
        || await Db.Set<Tache>().AnyAsync(t => t.Statut.WorkflowId == workflowId, ct)
        || await Db.Set<Ticket>().AnyAsync(t => t.Statut.WorkflowId == workflowId, ct);

    public async Task<bool> StatutEstUtiliseAsync(Guid statutId, CancellationToken ct = default) =>
        await Db.Set<Tache>().AnyAsync(t => t.StatutId == statutId, ct)
        || await Db.Set<Ticket>().AnyAsync(t => t.StatutId == statutId, ct);

    public Task<StatutWorkflow?> GetStatutAsync(Guid statutId, CancellationToken ct = default) =>
        Db.Set<StatutWorkflow>().AsNoTracking().FirstOrDefaultAsync(s => s.Id == statutId, ct);

    public void AjouterStatut(StatutWorkflow statut) => Db.Set<StatutWorkflow>().Add(statut);

    public void SupprimerStatut(StatutWorkflow statut) => Db.Set<StatutWorkflow>().Remove(statut);

    public void AjouterTransition(Transition transition) => Db.Set<Transition>().Add(transition);

    public void SupprimerTransition(Transition transition) => Db.Set<Transition>().Remove(transition);

    public void AppliquerVersionAttendue(Workflow workflow, uint version) =>
        Db.Entry(workflow).Property(e => e.VersionLigne).OriginalValue = version;

    public void AppliquerVersionAttendue(StatutWorkflow statut, uint version) =>
        Db.Entry(statut).Property(e => e.VersionLigne).OriginalValue = version;

    public void AppliquerVersionAttendue(Transition transition, uint version) =>
        Db.Entry(transition).Property(e => e.VersionLigne).OriginalValue = version;
}
