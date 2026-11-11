using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Conception;
using Gprojet.Backend.Entities.Modelisation;
using Microsoft.EntityFrameworkCore;

namespace Gprojet.Backend.Repositories.Conception;

internal sealed class EcranRepository(GpDbContext db) : IEcranRepository
{
    public Task VerrouillerAsync(Guid projetId, CancellationToken ct = default) => Numerotation.VerrouillerAsync(db, "ECR", projetId, ct);

    public Task VerrouillerEcranAsync(Guid ecranId, CancellationToken ct = default) => Numerotation.VerrouillerAsync(db, "ECRCHAMPS", ecranId, ct);

    public async Task<int> ProchainNumeroAsync(Guid projetId, CancellationToken ct = default)
    {
        await VerrouillerAsync(projetId, ct); // réentrant dans la transaction
        // SQL brut : le filtre global est_supprime ne doit pas s'appliquer (l'unicité du numéro couvre les écrans supprimés).
        return await db.Database.SqlQuery<int>($"""SELECT COALESCE(MAX(numero), 0) + 1 AS "Value" FROM conception.ecran WHERE projet_id = {projetId}""").SingleAsync(ct);
    }

    public async Task<PageResultat<Ecran>> RechercherAsync(Guid projetId, TypeEcran? type, StatutEcran? statut, string? moduleFonctionnel, string? recherche, PageRequete page, CancellationToken ct = default)
    {
        var requete = db.Set<Ecran>().AsNoTracking().Where(e => e.ProjetId == projetId);
        if (type is { } t) { requete = requete.Where(e => e.TypeEcran == t); }
        if (statut is { } s) { requete = requete.Where(e => e.Statut == s); }
        if (!string.IsNullOrWhiteSpace(moduleFonctionnel)) { requete = requete.Where(e => e.ModuleFonctionnel == moduleFonctionnel); }
        if (!string.IsNullOrWhiteSpace(recherche))
        {
            var motif = "%" + recherche.Trim().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";
            requete = requete.Where(e => EF.Functions.ILike(e.Nom, motif));
        }

        var total = await requete.CountAsync(ct);
        var elements = await requete.OrderBy(e => e.Numero).Skip(page.Decalage).Take(page.Taille).Include(e => e.Champs).Include(e => e.Actions).AsSplitQuery().ToListAsync(ct);
        return new PageResultat<Ecran>(elements, total, page.Page, page.Taille);
    }

    public async Task<IReadOnlyList<Ecran>> ListerAvecActionsAsync(Guid projetId, CancellationToken ct = default) =>
        await db.Set<Ecran>().AsNoTracking().Where(e => e.ProjetId == projetId).Include(e => e.Actions).OrderBy(e => e.Numero).AsSplitQuery().ToListAsync(ct);

    public Task<Ecran?> ObtenirFicheAsync(Guid projetId, Guid ecranId, CancellationToken ct = default) =>
        db.Set<Ecran>().Where(e => e.Id == ecranId && e.ProjetId == projetId)
            .Include(e => e.Champs.OrderBy(c => c.Ordre)).ThenInclude(c => c.Attribut)
            .Include(e => e.Actions.OrderBy(a => a.Ordre))
            .AsSplitQuery().FirstOrDefaultAsync(ct);

    public Task<bool> ExisteAsync(Guid projetId, Guid ecranId, CancellationToken ct = default) =>
        db.Set<Ecran>().AnyAsync(e => e.Id == ecranId && e.ProjetId == projetId, ct);

    public Task<Entite?> ObtenirEntiteAsync(Guid projetId, Guid entiteId, CancellationToken ct = default) =>
        db.Set<Entite>().Where(e => e.Id == entiteId && e.Module.Modele.ProjetId == projetId).Include(e => e.Attributs).FirstOrDefaultAsync(ct);

    public Task<Attribut?> ObtenirAttributAsync(Guid projetId, Guid attributId, CancellationToken ct = default) =>
        db.Set<Attribut>().FirstOrDefaultAsync(a => a.Id == attributId && a.Entite != null && a.Entite.Module.Modele.ProjetId == projetId, ct);

    public async Task DetacherCibleAsync(Guid ecranId, CancellationToken ct = default) =>
        await db.Set<ActionEcran>().Where(a => a.EcranCibleId == ecranId).ExecuteUpdateAsync(s => s.SetProperty(a => a.EcranCibleId, (Guid?)null), ct);

    public void Ajouter(Ecran ecran) => db.Set<Ecran>().Add(ecran);

    public void AjouterChamp(ChampEcran champ) => db.Set<ChampEcran>().Add(champ);

    public void AjouterAction(ActionEcran action) => db.Set<ActionEcran>().Add(action);

    public void Supprimer(Ecran ecran) => db.Set<Ecran>().Remove(ecran);

    public void Supprimer(ChampEcran champ) => db.Set<ChampEcran>().Remove(champ);

    public void Supprimer(ActionEcran action) => db.Set<ActionEcran>().Remove(action);
}
