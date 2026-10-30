using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Commun;
using Gprojet.Backend.Entities.Planification;
using Gprojet.Backend.Entities.Projets;
using Microsoft.EntityFrameworkCore;

namespace Gprojet.Backend.Repositories.Commun;

internal sealed class CommentaireRepository(GpDbContext db) : RepositoryBase<Commentaire>(db), ICommentaireRepository
{
    public async Task<Guid?> ProjetIdDeLaCibleAsync(TypeCibleCommentaire type, Guid cibleId, Perimetre perimetre, CancellationToken ct = default) => type switch
    {
        TypeCibleCommentaire.Projet => await Db.Set<Projet>().DansPerimetre(perimetre).Where(x => x.Id == cibleId).Select(x => (Guid?)x.Id).FirstOrDefaultAsync(ct),
        TypeCibleCommentaire.Phase => await Db.Set<Phase>().DansPerimetre(perimetre).Where(x => x.Id == cibleId).Select(x => (Guid?)x.ProjetId).FirstOrDefaultAsync(ct),
        TypeCibleCommentaire.Tache => await Db.Set<Tache>().DansPerimetre(perimetre).Where(x => x.Id == cibleId).Select(x => (Guid?)x.ProjetId).FirstOrDefaultAsync(ct),
        TypeCibleCommentaire.Ticket => await Db.Set<Ticket>().DansPerimetre(perimetre).Where(x => x.Id == cibleId).Select(x => (Guid?)x.ProjetId).FirstOrDefaultAsync(ct),
        _ => null,
    };

    public async Task<IReadOnlyList<Commentaire>> ListerAsync(TypeCibleCommentaire type, Guid cibleId, CancellationToken ct = default) =>
        await Db.Set<Commentaire>().Include(c => c.Auteur)
            .Where(c => c.TypeCible == type && c.CibleId == cibleId)
            .OrderBy(c => c.CreeLe).ThenBy(c => c.Id)
            .ToListAsync(ct);

    public Task<Commentaire?> ObtenirAsync(Guid id, CancellationToken ct = default) =>
        Db.Set<Commentaire>().Include(c => c.Auteur).FirstOrDefaultAsync(c => c.Id == id, ct);
}
