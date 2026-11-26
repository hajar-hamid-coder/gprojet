using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Exigences;
using Microsoft.EntityFrameworkCore;

namespace Gprojet.Backend.Repositories.Exigences;

internal sealed class ExigenceRepository(GpDbContext db) : RepositoryBase<Exigence>(db), IExigenceRepository
{
    public async Task<IReadOnlyList<Exigence>> ListerAsync(Guid projetId, CancellationToken ct = default) =>
        await Db.Set<Exigence>().AsNoTracking().Where(e => e.ProjetId == projetId && e.EstCourante).OrderBy(e => e.Numero).ToListAsync(ct);

    public async Task<PageResultat<Exigence>> RechercherAsync(Guid projetId, TypeExigence? type, StatutExigence? statut, PrioriteExigence? priorite, string? recherche, PageRequete page, CancellationToken ct = default)
    {
        var requete = Db.Set<Exigence>().AsNoTracking().Where(e => e.ProjetId == projetId && e.EstCourante);
        if (type is { } t) { requete = requete.Where(e => e.TypeExigence == t); }
        if (statut is { } s) { requete = requete.Where(e => e.Statut == s); }
        if (priorite is { } p) { requete = requete.Where(e => e.Priorite == p); }
        if (!string.IsNullOrWhiteSpace(recherche))
        {
            var motif = "%" + recherche.Trim().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";
            requete = requete.Where(e => EF.Functions.ILike(e.Titre, motif));
        }

        var total = await requete.CountAsync(ct);
        var elements = await requete.OrderBy(e => e.Numero).Skip(page.Decalage).Take(page.Taille).ToListAsync(ct);
        return new PageResultat<Exigence>(elements, total, page.Page, page.Taille);
    }

    public Task<Exigence?> ObtenirAsync(Guid projetId, Guid exigenceId, CancellationToken ct = default) =>
        Db.Set<Exigence>().FirstOrDefaultAsync(e => e.Id == exigenceId && e.ProjetId == projetId, ct);

    public Task<Exigence?> ObtenirCouranteAsync(Guid projetId, int numero, CancellationToken ct = default) =>
        Db.Set<Exigence>().FirstOrDefaultAsync(e => e.ProjetId == projetId && e.Numero == numero && e.EstCourante, ct);

    public async Task<IReadOnlyList<Exigence>> ListerVersionsAsync(Guid projetId, int numero, CancellationToken ct = default) =>
        await Db.Set<Exigence>().AsNoTracking().Where(e => e.ProjetId == projetId && e.Numero == numero).OrderByDescending(e => e.Version).ToListAsync(ct);

    public async Task ArchiverAsync(Exigence courante, Guid acteurId, DateTimeOffset maintenant, CancellationToken ct = default)
    {
        await Db.Set<Exigence>().Where(e => e.Id == courante.Id).ExecuteUpdateAsync(s => s
            .SetProperty(e => e.EstCourante, false)
            .SetProperty(e => e.Statut, StatutExigence.Obsolete)
            .SetProperty(e => e.ModifieLe, maintenant)
            .SetProperty(e => e.ModifiePar, acteurId), ct);
        courante.EstCourante = false;
        courante.Statut = StatutExigence.Obsolete;
        Db.Entry(courante).State = EntityState.Unchanged; // déjà écrite : SaveChanges ne doit pas la réécrire après l'insertion de la nouvelle
    }

    public async Task ReaffecterAsync(Guid ancienneId, Exigence nouvelle, CancellationToken ct = default)
    {
        foreach (var story in await Db.Set<UserStory>().Where(u => u.ExigenceId == ancienneId).ToListAsync(ct))
        {
            story.ExigenceId = nouvelle.Id;
        }

        foreach (var lien in await Db.Set<LienTracabilite>().Where(l => l.ExigenceId == ancienneId).ToListAsync(ct))
        {
            lien.ExigenceId = nouvelle.Id;
        }
    }

    public void AjouterLien(LienTracabilite lien) => Db.Set<LienTracabilite>().Add(lien);

    public Task<bool> ExisteParPostItAsync(Guid postItId, CancellationToken ct = default) =>
        Db.Set<Exigence>().AnyAsync(e => e.PostItId == postItId, ct);

    public Task<bool> ExisteParIdeeAsync(Guid ideeId, CancellationToken ct = default) =>
        Db.Set<Exigence>().AnyAsync(e => e.IdeeId == ideeId, ct);

    public async Task<IReadOnlyDictionary<Guid, int>> NumerosParPostItAsync(Guid sessionId, CancellationToken ct = default) =>
        await Db.Set<Exigence>().AsNoTracking().Where(e => e.PostIt!.SessionId == sessionId)
            .ToDictionaryAsync(e => e.PostItId!.Value, e => e.Numero, ct);

    public Task<int?> NumeroDuPostItAsync(Guid postItId, CancellationToken ct = default) =>
        Db.Set<Exigence>().AsNoTracking().Where(e => e.PostItId == postItId).Select(e => (int?)e.Numero).FirstOrDefaultAsync(ct);

    public Task VerrouillerAsync(Guid projetId, CancellationToken ct = default) => Numerotation.VerrouillerAsync(Db, "EXG", projetId, ct);

    public async Task<int> ProchainNumeroAsync(Guid projetId, CancellationToken ct = default)
    {
        await VerrouillerAsync(projetId, ct); // réentrant dans la transaction
        // SQL brut : le filtre global est_supprime ne doit pas s'appliquer ; toutes les versions comptent (MAX du numéro).
        return await Db.Database.SqlQuery<int>($"""SELECT COALESCE(MAX(numero), 0) + 1 AS "Value" FROM exigences.exigence WHERE projet_id = {projetId}""").SingleAsync(ct);
    }
}
