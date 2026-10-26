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
}
