using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Commun;
using Gprojet.Backend.Entities.Projets;
using Microsoft.EntityFrameworkCore;

namespace Gprojet.Backend.Repositories.Projets;

internal sealed class ProjetRepository(GpDbContext db) : RepositoryBase<Projet>(db), IProjetRepository
{
    public Task<Projet?> ObtenirAsync(Guid id, Perimetre perimetre, CancellationToken ct = default) =>
        Db.Set<Projet>().AsNoTracking().DansPerimetre(perimetre)
            .Include(p => p.Phases.OrderBy(ph => ph.Ordre))
            .FirstOrDefaultAsync(p => p.Id == id, ct);

    public async Task<string> ObtenirPrefixeCodeAsync(CancellationToken ct = default)
    {
        var valeur = await Db.Set<Parametre>().AsNoTracking().Where(p => p.Cle == "projet.prefixe_code").Select(p => p.Valeur).FirstOrDefaultAsync(ct);
        return string.IsNullOrWhiteSpace(valeur) ? "PRJ" : valeur.Trim();
    }

    public async Task<Projet?> VerrouillerPourAffectationAsync(Guid id, Perimetre perimetre, CancellationToken ct = default)
    {
        if (Db.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException("Le verrou du projet n'a de sens que dans la transaction du cas d'usage (IUnitOfWork.ExecuterDansTransactionAsync).");
        }

        await Db.Database.ExecuteSqlAsync($"SELECT 1 FROM projet.projet WHERE id = {id} FOR UPDATE", ct);
        return await Db.Set<Projet>().DansPerimetre(perimetre)
            .Include(p => p.AffectationProjets)
            .FirstOrDefaultAsync(p => p.Id == id, ct);
    }

    public Task<bool> EstVisibleAsync(Guid id, Perimetre perimetre, CancellationToken ct = default) =>
        Db.Set<Projet>().DansPerimetre(perimetre).AnyAsync(p => p.Id == id, ct);

    public async Task<IReadOnlyList<AffectationProjet>> ListerAffectationsAsync(Guid projetId, CancellationToken ct = default) =>
        await Db.Set<AffectationProjet>().AsNoTracking()
            .Include(a => a.EntiteSource)
            .Include(a => a.EntiteCible)
            .Where(a => a.ProjetId == projetId)
            .OrderBy(a => a.DateAffectation).ThenBy(a => a.Id)
            .ToListAsync(ct);

    public void AjouterAffectation(AffectationProjet affectation) => Db.Set<AffectationProjet>().Add(affectation);
}
