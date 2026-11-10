using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Deploiement;
using Microsoft.EntityFrameworkCore;

namespace Gprojet.Backend.Repositories.Deploiement;

internal sealed class DeploiementRepository(GpDbContext db) : RepositoryBase<ExecutionDeploiement>(db), IDeploiementRepository
{
    public async Task<PageResultat<ExecutionDeploiement>> ListerAsync(Guid projetId, Guid? environnementId, PageRequete page, CancellationToken ct = default)
    {
        var requete = Db.Set<ExecutionDeploiement>().AsNoTracking()
            .Where(e => e.Environnement.ProjetId == projetId && (environnementId == null || e.EnvironnementId == environnementId));
        var total = await requete.CountAsync(ct);
        var elements = await requete.Include(e => e.Environnement).Include(e => e.DeployePar)
            .OrderByDescending(e => e.DebutLe).ThenByDescending(e => e.Id).Skip(page.Decalage).Take(page.Taille).ToListAsync(ct);
        return new PageResultat<ExecutionDeploiement>(elements, total, page.Page, page.Taille);
    }

    public Task<ExecutionDeploiement?> ObtenirAsync(Guid projetId, Guid id, CancellationToken ct = default) =>
        Db.Set<ExecutionDeploiement>().Include(e => e.Environnement).Include(e => e.DeployePar)
            .FirstOrDefaultAsync(e => e.Id == id && e.Environnement.ProjetId == projetId, ct);

    public Task<bool> ExisteEnCoursAsync(Guid environnementId, CancellationToken ct = default) =>
        Db.Set<ExecutionDeploiement>().AnyAsync(e => e.EnvironnementId == environnementId && e.Statut == StatutDeploiement.EnCours, ct);

    public Task<bool> ExisteEnAttenteAsync(Guid environnementId, CancellationToken ct = default) =>
        Db.Set<ExecutionDeploiement>().AnyAsync(e => e.EnvironnementId == environnementId && e.Statut == StatutDeploiement.Planifie, ct);

    public Task<ExecutionDeploiement?> PrecedenteReussieAsync(Guid environnementId, string versionActuelle, CancellationToken ct = default) =>
        Db.Set<ExecutionDeploiement>().AsNoTracking().Where(e => e.EnvironnementId == environnementId && e.Statut == StatutDeploiement.Reussi && e.Version != versionActuelle)
            .OrderByDescending(e => e.FinLe).ThenByDescending(e => e.Id).FirstOrDefaultAsync(ct);

    public Task<ExecutionDeploiement?> DerniereReussieAsync(Guid environnementId, CancellationToken ct = default) =>
        Db.Set<ExecutionDeploiement>().AsNoTracking().Where(e => e.EnvironnementId == environnementId && e.Statut == StatutDeploiement.Reussi)
            .OrderByDescending(e => e.FinLe).ThenByDescending(e => e.Id).FirstOrDefaultAsync(ct);

    // Pas d'index sur pipeline_id : la table reste petite (quelques déploiements par jour) ; en créer un si l'historique grossit.
    public Task<ExecutionDeploiement?> ObtenirParPipelineAsync(string pipelineId, CancellationToken ct = default) =>
        Db.Set<ExecutionDeploiement>().FirstOrDefaultAsync(e => e.PipelineId == pipelineId, ct);

    public async Task<IReadOnlyList<ExecutionDeploiement>> ListerDepuisAsync(Guid environnementId, DateTimeOffset depuis, CancellationToken ct = default) =>
        await Db.Set<ExecutionDeploiement>().AsNoTracking()
            .Where(e => e.EnvironnementId == environnementId && (e.FinLe ?? e.DebutLe) >= depuis).ToListAsync(ct);
}
