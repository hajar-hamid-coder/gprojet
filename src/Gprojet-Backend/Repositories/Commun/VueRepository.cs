using System.Linq.Expressions;
using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Commun;
using Gprojet.Backend.Entities.Organisation;
using Gprojet.Backend.Entities.Planification;
using Gprojet.Backend.Entities.Projets;
using Microsoft.EntityFrameworkCore;

namespace Gprojet.Backend.Repositories.Commun;

internal sealed class VueRepository(GpDbContext db) : RepositoryBase<VueEnregistree>(db), IVueRepository
{
    public async Task<VueEnregistree?> ObtenirVisibleAsync(Guid agentId, Guid vueId, CancellationToken ct = default) =>
        await (await VisiblesAsync(agentId, suivi: true, ct)).FirstOrDefaultAsync(v => v.Id == vueId, ct);

    public async Task<IReadOnlyList<VueEnregistree>> ListerVisiblesAsync(Guid agentId, CibleVue? cible, CancellationToken ct = default)
    {
        var requete = await VisiblesAsync(agentId, suivi: false, ct);
        if (cible is { } c)
        {
            requete = requete.Where(v => v.Cible == c);
        }

        return await requete.OrderByDescending(v => v.AgentId == agentId).ThenBy(v => v.Nom).ThenBy(v => v.Id).ToListAsync(ct);
    }

    public Task<bool> NomUtiliseAsync(Guid agentId, CibleVue cible, string nom, Guid? sauf, CancellationToken ct = default) =>
        Db.Set<VueEnregistree>().AnyAsync(v => v.AgentId == agentId && v.Cible == cible && v.Nom == nom && v.Id != sauf, ct);

    public Task<bool> EntiteVisibleAsync(Perimetre perimetre, Guid entiteId, CancellationToken ct = default) =>
        Db.Set<EntiteOrganisationnelle>().DansPerimetre(perimetre).AnyAsync(e => e.Id == entiteId, ct);

    public async Task<IReadOnlyList<LigneVue>> ListerProjetsAsync(Perimetre perimetre, Expression<Func<Projet, bool>> filtre, int limite, CancellationToken ct = default)
    {
        var lignes = await Db.Set<Projet>().AsNoTracking().DansPerimetre(perimetre).Where(filtre)
            .OrderBy(p => p.Code).ThenBy(p => p.Id).Take(limite)
            .Select(p => new { p.Id, p.Code, p.Intitule, p.Statut, p.Priorite, Echeance = p.DateFinPrevue }).ToListAsync(ct);
        return [.. lignes.Select(l => new LigneVue(l.Id, l.Id, l.Code, l.Intitule, ValeurEnumSql.VersSql(l.Statut), ValeurEnumSql.VersSql(l.Priorite), l.Echeance))];
    }

    public async Task<IReadOnlyList<LigneVue>> ListerTachesAsync(Perimetre perimetre, Expression<Func<Tache, bool>> filtre, int limite, CancellationToken ct = default)
    {
        var lignes = await Db.Set<Tache>().AsNoTracking().DansPerimetre(perimetre).Where(filtre)
            .OrderBy(t => t.CodeWbs).ThenBy(t => t.Id).Take(limite)
            .Select(t => new { t.Id, t.ProjetId, t.CodeWbs, t.Titre, Statut = t.Statut.Code, t.Priorite, Echeance = t.DateFinPrevue }).ToListAsync(ct);
        return [.. lignes.Select(l => new LigneVue(l.Id, l.ProjetId, l.CodeWbs, l.Titre, l.Statut, ValeurEnumSql.VersSql(l.Priorite), l.Echeance))];
    }

    public async Task<IReadOnlyList<LigneVue>> ListerTicketsAsync(Perimetre perimetre, Expression<Func<Ticket, bool>> filtre, int limite, CancellationToken ct = default)
    {
        var lignes = await Db.Set<Ticket>().AsNoTracking().DansPerimetre(perimetre).Where(filtre)
            .OrderBy(t => t.Numero).ThenBy(t => t.Id).Take(limite)
            .Select(t => new { t.Id, t.ProjetId, t.Numero, t.Titre, Statut = t.Statut.Code, t.Priorite, Echeance = t.DateEcheance }).ToListAsync(ct);
        return [.. lignes.Select(l => new LigneVue(l.Id, l.ProjetId, l.Numero, l.Titre, l.Statut, ValeurEnumSql.VersSql(l.Priorite), l.Echeance))];
    }

    /// <summary>Vues de l'agent, plus celles partagées avec l'entité de l'agent ou l'un de ses ancêtres (<c>chemin_partage @&gt; chemin_agent</c>).</summary>
    private async Task<IQueryable<VueEnregistree>> VisiblesAsync(Guid agentId, bool suivi, CancellationToken ct)
    {
        var chemin = await Db.Set<Agent>().Where(a => a.Id == agentId).Select(a => a.Entite.Chemin).FirstOrDefaultAsync(ct);
        var requete = suivi ? Db.Set<VueEnregistree>() : Db.Set<VueEnregistree>().AsNoTracking();
        requete = requete.Include(v => v.Agent).Include(v => v.PartageEntite);
        return chemin is null
            ? requete.Where(v => v.AgentId == agentId)
            : requete.Where(v => v.AgentId == agentId
                || (v.PartageEntite != null && ((LTree)v.PartageEntite.Chemin).IsAncestorOf(new LTree(chemin))));
    }
}
