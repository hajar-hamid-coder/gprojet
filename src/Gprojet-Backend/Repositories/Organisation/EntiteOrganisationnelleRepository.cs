using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Organisation;
using Microsoft.EntityFrameworkCore;

namespace Gprojet.Backend.Repositories.Organisation;

internal sealed class EntiteOrganisationnelleRepository(GpDbContext db) : RepositoryBase<EntiteOrganisationnelle>(db), IEntiteOrganisationnelleRepository
{
    public Task<EntiteOrganisationnelle?> ObtenirDirigeeAsync(Guid agentId, CancellationToken ct = default) =>
        Db.Set<EntiteOrganisationnelle>().AsNoTracking().FirstOrDefaultAsync(e => e.ResponsableId == agentId && e.Actif, ct);

    public async Task<IReadOnlyList<EntiteOrganisationnelle>> ListerAvecResponsableAsync(CancellationToken ct = default) =>
        await Db.Set<EntiteOrganisationnelle>().AsNoTracking().Include(e => e.Responsable)
            .Where(e => e.Actif && e.Responsable != null && e.Responsable.Actif).OrderBy(e => e.Chemin).ToListAsync(ct);

    public async Task<IReadOnlyList<EntiteOrganisationnelle>> ListerDelegueesAsync(Guid delegataireId, DateOnly jour, CancellationToken ct = default) =>
        await Db.Set<Delegation>().AsNoTracking()
            .Where(DelegationsActives.Recues(delegataireId, jour))
            .Select(d => d.Entite)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<EntiteOrganisationnelle>> ListerAsync(Perimetre perimetre, CancellationToken ct = default) =>
        await Db.Set<EntiteOrganisationnelle>().AsNoTracking().DansPerimetre(perimetre).OrderBy(e => e.Chemin).ToListAsync(ct);

    public async Task<IReadOnlyList<EntiteResume>> ListerResumesAsync(Perimetre perimetre, CancellationToken ct = default) =>
        await Resumes(Db.Set<EntiteOrganisationnelle>().AsNoTracking().DansPerimetre(perimetre).OrderBy(e => e.Chemin)).ToListAsync(ct);

    public Task<EntiteResume?> ObtenirResumeAsync(Guid id, CancellationToken ct = default) =>
        Resumes(Db.Set<EntiteOrganisationnelle>().AsNoTracking().Where(e => e.Id == id)).FirstOrDefaultAsync(ct);

    private IQueryable<EntiteResume> Resumes(IQueryable<EntiteOrganisationnelle> entites) =>
        entites.Select(e => new EntiteResume(
            e,
            e.Responsable == null ? null : e.Responsable.Prenom + " " + e.Responsable.Nom,
            Db.Set<Agent>().Count(a => a.EntiteId == e.Id && a.Actif)));

    public Task<bool> CodeExisteAsync(string code, CancellationToken ct = default) =>
        Db.Set<EntiteOrganisationnelle>().AnyAsync(e => e.Code == code, ct);

    public Task<bool> ASousEntiteActiveAsync(Guid entiteId, CancellationToken ct = default) =>
        Db.Set<EntiteOrganisationnelle>().AnyAsync(e => e.ParentId == entiteId && e.Actif, ct);

    public Task<bool> AAgentActifAsync(Guid entiteId, CancellationToken ct = default) =>
        Db.Set<Agent>().AnyAsync(a => a.EntiteId == entiteId && a.Actif, ct);

    public Task<Agent?> ObtenirAgentActifAsync(Guid agentId, CancellationToken ct = default) =>
        Db.Set<Agent>().AsNoTracking().Include(a => a.Entite).FirstOrDefaultAsync(a => a.Id == agentId && a.Actif, ct);

    public void AppliquerVersionAttendue(EntiteOrganisationnelle entite, uint version) =>
        Db.Entry(entite).Property(e => e.VersionLigne).OriginalValue = version;

    public Task DeplacerSousArbreAsync(Guid entiteId, string ancienChemin, string nouveauChemin, Guid modifiePar, CancellationToken ct = default) =>
        Db.Database.ExecuteSqlAsync($"""
            WITH entites AS (
                UPDATE org.entite_organisationnelle
                SET chemin = {nouveauChemin}::ltree || subpath(chemin, nlevel({ancienChemin}::ltree)), modifie_le = now(), modifie_par = {modifiePar}
                WHERE chemin <@ {ancienChemin}::ltree AND id <> {entiteId}
                RETURNING 1)
            UPDATE projet.projet
            SET chemin_entite = CASE WHEN chemin_entite = {ancienChemin}::ltree THEN {nouveauChemin}::ltree
                                     ELSE {nouveauChemin}::ltree || subpath(chemin_entite, nlevel({ancienChemin}::ltree)) END
            WHERE chemin_entite <@ {ancienChemin}::ltree
            """, ct);
}
