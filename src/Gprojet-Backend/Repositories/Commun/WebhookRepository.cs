using Gprojet.Backend.Entities.Commun;
using Microsoft.EntityFrameworkCore;

namespace Gprojet.Backend.Repositories.Commun;

internal sealed class WebhookRepository(GpDbContext db) : RepositoryBase<WebhookSortant>(db), IWebhookRepository
{
    public Task<WebhookSortant?> ObtenirAsync(Guid projetId, Guid webhookId, CancellationToken ct = default) =>
        Db.Set<WebhookSortant>().FirstOrDefaultAsync(w => w.Id == webhookId && w.ProjetId == projetId, ct);

    public async Task<IReadOnlyList<WebhookSortant>> ListerAsync(Guid projetId, CancellationToken ct = default) =>
        await Db.Set<WebhookSortant>().AsNoTracking().Where(w => w.ProjetId == projetId).OrderBy(w => w.CreeLe).ThenBy(w => w.Id).ToListAsync(ct);

    public async Task<IReadOnlyList<WebhookSortant>> ListerActifsAsync(Guid projetId, string evenement, CancellationToken ct = default) =>
        await Db.Set<WebhookSortant>().AsNoTracking().Where(w => w.ProjetId == projetId && w.EstActif && w.Evenements.Contains(evenement)).ToListAsync(ct);
}
