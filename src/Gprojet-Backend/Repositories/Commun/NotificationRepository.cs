using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Commun;
using Gprojet.Backend.Entities.Organisation;
using Gprojet.Backend.Entities.Projets;
using Microsoft.EntityFrameworkCore;

namespace Gprojet.Backend.Repositories.Commun;

internal sealed class NotificationRepository(GpDbContext db) : RepositoryBase<Notification>(db), INotificationRepository
{
    public void AjouterPreference(PreferenceNotification preference) => Db.Set<PreferenceNotification>().Add(preference);

    public async Task<PageResultat<Notification>> ListerAsync(Guid destinataireId, bool nonLuesSeulement, PageRequete page, CancellationToken ct = default)
    {
        var requete = Db.Set<Notification>().AsNoTracking().Where(n => n.DestinataireId == destinataireId && (!nonLuesSeulement || !n.EstLue));
        var total = await requete.CountAsync(ct);
        var elements = await requete.OrderByDescending(n => n.CreeLe).ThenByDescending(n => n.Id).Skip(page.Decalage).Take(page.Taille).ToListAsync(ct);
        return new PageResultat<Notification>(elements, total, page.Page, page.Taille);
    }

    public Task<int> CompterNonLuesAsync(Guid destinataireId, CancellationToken ct = default) =>
        Db.Set<Notification>().CountAsync(n => n.DestinataireId == destinataireId && !n.EstLue, ct);

    public Task<Notification?> ObtenirAsync(Guid id, Guid destinataireId, CancellationToken ct = default) =>
        Db.Set<Notification>().FirstOrDefaultAsync(n => n.Id == id && n.DestinataireId == destinataireId, ct);

    public async Task<IReadOnlyList<Notification>> ListerNonLuesSuiviesAsync(Guid destinataireId, CancellationToken ct = default) =>
        await Db.Set<Notification>().Where(n => n.DestinataireId == destinataireId && !n.EstLue).ToListAsync(ct);

    public async Task<IReadOnlyList<PreferenceNotification>> ListerPreferencesAsync(Guid agentId, CancellationToken ct = default) =>
        await Db.Set<PreferenceNotification>().Where(p => p.AgentId == agentId).ToListAsync(ct);

    public async Task<bool> TypeActifAsync(Guid agentId, string type, CancellationToken ct = default) =>
        !await Db.Set<PreferenceNotification>().AnyAsync(p => p.AgentId == agentId && p.Type == type && !p.EstActive, ct);

    public async Task<IReadOnlyList<Notification>> ListerNonLuesActifsAsync(CancellationToken ct = default) =>
        await Db.Set<Notification>().AsNoTracking().Include(n => n.Destinataire)
            .Where(n => !n.EstLue && n.Destinataire.Actif)
            .Where(n => !Db.Set<PreferenceNotification>().Any(p => p.AgentId == n.DestinataireId && p.Type == n.Type && !p.EstActive))
            .OrderBy(n => n.DestinataireId).ThenByDescending(n => n.CreeLe)
            .ToListAsync(ct);

    public Task<Guid?> ChefProjetActifAsync(Guid projetId, CancellationToken ct = default) =>
        Db.Set<Projet>().Where(p => p.Id == projetId && p.ChefProjet != null && p.ChefProjet.Actif).Select(p => p.ChefProjetId).FirstOrDefaultAsync(ct);

    public Task<Guid?> ResponsableActifAsync(Guid entiteId, CancellationToken ct = default) =>
        Db.Set<EntiteOrganisationnelle>().Where(e => e.Id == entiteId && e.Responsable != null && e.Responsable.Actif).Select(e => e.ResponsableId).FirstOrDefaultAsync(ct);
}
