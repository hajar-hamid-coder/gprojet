using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Exigences;
using Microsoft.EntityFrameworkCore;

namespace Gprojet.Backend.Repositories.Exigences;

internal sealed class DemandeChangementRepository(GpDbContext db) : RepositoryBase<DemandeChangement>(db), IDemandeChangementRepository
{
    public async Task<PageResultat<DemandeChangement>> ListerAsync(Guid projetId, StatutDemandeChangement? statut, PageRequete page, CancellationToken ct = default)
    {
        var requete = Db.Set<DemandeChangement>().AsNoTracking().Where(d => d.ProjetId == projetId);
        if (statut is { } s) { requete = requete.Where(d => d.Statut == s); }

        var total = await requete.CountAsync(ct);
        var elements = await requete.OrderByDescending(d => d.Numero).Skip(page.Decalage).Take(page.Taille).ToListAsync(ct);
        return new PageResultat<DemandeChangement>(elements, total, page.Page, page.Taille);
    }

    public Task<DemandeChangement?> ObtenirAsync(Guid projetId, Guid demandeId, CancellationToken ct = default) =>
        Db.Set<DemandeChangement>().FirstOrDefaultAsync(d => d.Id == demandeId && d.ProjetId == projetId, ct);

    public async Task<int> ProchainNumeroAsync(Guid projetId, CancellationToken ct = default)
    {
        await Numerotation.VerrouillerAsync(Db, "DC", projetId, ct);
        return await Db.Database.SqlQuery<int>($"""SELECT COALESCE(MAX(numero), 0) + 1 AS "Value" FROM exigences.demande_changement WHERE projet_id = {projetId}""").SingleAsync(ct);
    }
}
