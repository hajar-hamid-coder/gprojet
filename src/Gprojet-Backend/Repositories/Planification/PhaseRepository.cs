using Gprojet.Backend.Entities.Commun;
using Gprojet.Backend.Entities.Planification;
using Microsoft.EntityFrameworkCore;

namespace Gprojet.Backend.Repositories.Planification;

internal sealed class PhaseRepository(GpDbContext db) : RepositoryBase<Phase>(db), IPhaseRepository
{
    public async Task<IReadOnlyList<Phase>> ListerAsync(Guid projetId, CancellationToken ct = default) =>
        await Db.Set<Phase>().Include(p => p.Livrables).AsSplitQuery().AsNoTracking()
            .Where(p => p.ProjetId == projetId).OrderBy(p => p.Ordre).ThenBy(p => p.Id).ToListAsync(ct);

    public Task<List<Phase>> ListerSuiviesAsync(Guid projetId, CancellationToken ct = default) =>
        Db.Set<Phase>().Where(p => p.ProjetId == projetId).OrderBy(p => p.Ordre).ThenBy(p => p.Id).ToListAsync(ct);

    public Task<Phase?> ObtenirAsync(Guid projetId, Guid phaseId, CancellationToken ct = default) =>
        Db.Set<Phase>().Include(p => p.Livrables).FirstOrDefaultAsync(p => p.Id == phaseId && p.ProjetId == projetId, ct);

    public Task<bool> ATachesAsync(Guid phaseId, CancellationToken ct = default) =>
        Db.Set<Tache>().AnyAsync(t => t.PhaseId == phaseId, ct);

    public void AjouterLivrable(Livrable livrable) => Db.Set<Livrable>().Add(livrable);

    public void SupprimerLivrable(Livrable livrable) => Db.Set<Livrable>().Remove(livrable);

    public Task<List<ValidationPhase>> ListerValidationsAsync(Guid phaseId, CancellationToken ct = default) =>
        Db.Set<ValidationPhase>().Where(v => v.PhaseId == phaseId).OrderBy(v => v.Tour).ThenBy(v => v.OrdreNiveau).ToListAsync(ct);

    public void AjouterValidation(ValidationPhase validation) => Db.Set<ValidationPhase>().Add(validation);

    public async Task<bool> ValidationDivisionActiveAsync(CancellationToken ct = default)
    {
        var valeur = await Db.Set<Parametre>().AsNoTracking().Where(p => p.Cle == "phase.validation_chef_division").Select(p => p.Valeur).FirstOrDefaultAsync(ct);
        return bool.TryParse(valeur?.Trim(), out var active) && active;
    }

    public void AppliquerVersionAttendue(Phase phase, uint version) =>
        Db.Entry(phase).Property(e => e.VersionLigne).OriginalValue = version;

    public void AppliquerVersionAttendue(Livrable livrable, uint version) =>
        Db.Entry(livrable).Property(e => e.VersionLigne).OriginalValue = version;
}
