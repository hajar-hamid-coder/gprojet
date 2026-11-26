using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Planification;
using Gprojet.Backend.Entities.Wiki;
using Microsoft.EntityFrameworkCore;

namespace Gprojet.Backend.Repositories.Wiki;

internal sealed class WikiRepository(GpDbContext db) : IWikiRepository
{
    public async Task<IReadOnlyList<PageWiki>> ListerPagesAsync(Guid projetId, CancellationToken ct = default) =>
        await db.Set<PageWiki>().AsNoTracking().Where(p => p.ProjetId == projetId).OrderBy(p => p.Ordre).ThenBy(p => p.Titre).ToListAsync(ct);

    public Task<PageWiki?> ObtenirPageAsync(Guid projetId, Guid pageId, CancellationToken ct = default) =>
        db.Set<PageWiki>().FirstOrDefaultAsync(p => p.Id == pageId && p.ProjetId == projetId, ct);

    public Task<bool> ADesEnfantsAsync(Guid pageId, CancellationToken ct = default) =>
        db.Set<PageWiki>().AnyAsync(p => p.ParentId == pageId, ct);

    public async Task<IReadOnlyList<VersionPageWiki>> ListerVersionsAsync(Guid pageId, CancellationToken ct = default) =>
        await db.Set<VersionPageWiki>().AsNoTracking().Where(v => v.PageId == pageId).OrderByDescending(v => v.Numero).ToListAsync(ct);

    public Task<VersionPageWiki?> ObtenirVersionAsync(Guid pageId, int numero, CancellationToken ct = default) =>
        db.Set<VersionPageWiki>().AsNoTracking().FirstOrDefaultAsync(v => v.PageId == pageId && v.Numero == numero, ct);

    // DansPerimetre : le titre d'un ticket invisible de l'appelant ne sort jamais de cette requête.
    public async Task<IReadOnlyDictionary<string, string>> TitresTicketsVisiblesAsync(IReadOnlyCollection<string> numeros, Perimetre perimetre, CancellationToken ct = default) =>
        numeros.Count == 0
            ? new Dictionary<string, string>()
            : await db.Set<Ticket>().AsNoTracking().DansPerimetre(perimetre).Where(t => numeros.Contains(t.Numero)).ToDictionaryAsync(t => t.Numero, t => t.Titre, ct);

    public void Ajouter(PageWiki page) => db.Set<PageWiki>().Add(page);

    public void Ajouter(VersionPageWiki version) => db.Set<VersionPageWiki>().Add(version);

    public void Supprimer(PageWiki page) => db.Set<PageWiki>().Remove(page);
}
