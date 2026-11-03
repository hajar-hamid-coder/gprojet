using Gprojet.Backend.Common;
using Gprojet.Backend.Entities;
using Gprojet.Backend.Entities.Modelisation;
using Gprojet.Backend.Entities.Projets;
using Microsoft.EntityFrameworkCore;

namespace Gprojet.Backend.Repositories.Modelisation;

internal sealed class ModeleRepository(GpDbContext db) : IModeleRepository
{
    public void Ajouter(EntiteAuditable entite) => db.Add(entite);

    public void Supprimer(EntiteAuditable entite) => db.Remove(entite);

    public void AppliquerVersionAttendue(EntiteAuditable entite, uint version) =>
        db.Entry(entite).Property(e => e.VersionLigne).OriginalValue = version;

    public async Task<IReadOnlyList<ModeleDomaine>> ListerModelesAsync(Guid projetId, CancellationToken ct = default) =>
        await db.Set<ModeleDomaine>().AsNoTracking().Where(m => m.ProjetId == projetId).OrderBy(m => m.Version).ToListAsync(ct);

    public Task<ModeleDomaine?> ObtenirModeleAsync(Guid projetId, Guid modeleId, CancellationToken ct = default) =>
        db.Set<ModeleDomaine>().FirstOrDefaultAsync(m => m.Id == modeleId && m.ProjetId == projetId, ct);

    public Task<ModeleDomaine?> ChargerModeleCompletAsync(Guid projetId, Guid modeleId, CancellationToken ct = default) =>
        db.Set<ModeleDomaine>()
            .Include(m => m.Modules).ThenInclude(mo => mo.Entites).ThenInclude(e => e.Attributs)
            .Include(m => m.Modules).ThenInclude(mo => mo.Entites).ThenInclude(e => e.IndexEntites).ThenInclude(i => i.IndexAttributs)
            .Include(m => m.Modules).ThenInclude(mo => mo.Entites).ThenInclude(e => e.Methodes).ThenInclude(me => me.ParametreMethodes)
            .Include(m => m.Modules).ThenInclude(mo => mo.Enumerations).ThenInclude(e => e.ValeurEnumerations)
            .Include(m => m.Associations).ThenInclude(a => a.Pattes)
            .Include(m => m.Associations).ThenInclude(a => a.Attributs)
            .AsSplitQuery().AsNoTracking().FirstOrDefaultAsync(m => m.Id == modeleId && m.ProjetId == projetId, ct);

    public async Task<int> DerniereVersionAsync(Guid projetId, CancellationToken ct = default) =>
        await db.Set<ModeleDomaine>().Where(m => m.ProjetId == projetId).MaxAsync(m => (int?)m.Version, ct) ?? 0;

    public async Task<IReadOnlyList<Guid>> ArchitectesActifsAsync(Guid projetId, DateOnly jour, CancellationToken ct = default) =>
        await db.Set<MembreProjet>().AsNoTracking()
            .Where(m => m.ProjetId == projetId && m.Agent.Actif && m.Agent.Fonction != null && m.Agent.Fonction.Code == "ARCHITECTE"
                        && (m.DateDebut == null || m.DateDebut <= jour) && (m.DateFin == null || m.DateFin >= jour))
            .Select(m => m.AgentId).ToListAsync(ct);

    public async Task<bool> ModeleAContenuAsync(Guid modeleId, CancellationToken ct = default) =>
        await db.Set<Module>().AnyAsync(m => m.ModeleId == modeleId, ct) || await db.Set<Association>().AnyAsync(a => a.ModeleId == modeleId, ct);

    public async Task<IReadOnlyList<Module>> ListerModulesAsync(Guid modeleId, CancellationToken ct = default) =>
        await db.Set<Module>().AsNoTracking().Where(m => m.ModeleId == modeleId).OrderBy(m => m.Ordre).ThenBy(m => m.Code).ToListAsync(ct);

    public Task<Module?> ObtenirModuleAsync(Guid modeleId, Guid moduleId, CancellationToken ct = default) =>
        db.Set<Module>().FirstOrDefaultAsync(m => m.Id == moduleId && m.ModeleId == modeleId, ct);

    public Task<bool> ModuleCodeExisteAsync(Guid modeleId, string code, Guid? exclureId, CancellationToken ct = default) =>
        db.Set<Module>().AnyAsync(m => m.ModeleId == modeleId && m.Code == code && m.Id != exclureId, ct);

    public async Task<bool> ModuleAContenuAsync(Guid moduleId, CancellationToken ct = default) =>
        await db.Set<Entite>().AnyAsync(e => e.ModuleId == moduleId, ct) || await db.Set<Enumeration>().AnyAsync(e => e.ModuleId == moduleId, ct);

    public async Task<IReadOnlyList<Enumeration>> ListerEnumerationsAsync(Guid modeleId, Guid? moduleId, CancellationToken ct = default) =>
        await db.Set<Enumeration>().Include(e => e.ValeurEnumerations.OrderBy(v => v.Ordre).ThenBy(v => v.Code)).AsSplitQuery().AsNoTracking()
            .Where(e => e.Module.ModeleId == modeleId && (moduleId == null || e.ModuleId == moduleId))
            .OrderBy(e => e.NomTechnique).ToListAsync(ct);

    public Task<Enumeration?> ObtenirEnumerationAsync(Guid modeleId, Guid enumerationId, CancellationToken ct = default) =>
        db.Set<Enumeration>().Include(e => e.ValeurEnumerations.OrderBy(v => v.Ordre).ThenBy(v => v.Code))
            .FirstOrDefaultAsync(e => e.Id == enumerationId && e.Module.ModeleId == modeleId, ct);

    public Task<bool> EnumerationNomExisteAsync(Guid moduleId, string nomTechnique, Guid? exclureId, CancellationToken ct = default) =>
        db.Set<Enumeration>().AnyAsync(e => e.ModuleId == moduleId && e.NomTechnique == nomTechnique && e.Id != exclureId, ct);

    public Task<bool> EnumerationUtiliseeAsync(Guid enumerationId, CancellationToken ct = default) =>
        db.Set<Attribut>().AnyAsync(a => a.EnumerationId == enumerationId, ct);

    public async Task<IReadOnlyList<Entite>> ListerEntitesAsync(Guid modeleId, Guid? moduleId, CancellationToken ct = default) =>
        await db.Set<Entite>().AsNoTracking()
            .Where(e => e.Module.ModeleId == modeleId && (moduleId == null || e.ModuleId == moduleId))
            .OrderBy(e => e.NomTechnique).ToListAsync(ct);

    public Task<Entite?> ObtenirEntiteAsync(Guid modeleId, Guid entiteId, CancellationToken ct = default) =>
        db.Set<Entite>().FirstOrDefaultAsync(e => e.Id == entiteId && e.Module.ModeleId == modeleId, ct);

    public Task<Entite?> ObtenirEntiteCompleteAsync(Guid modeleId, Guid entiteId, CancellationToken ct = default) =>
        db.Set<Entite>().Include(e => e.Attributs).Include(e => e.Pattes)
            .Include(e => e.IndexEntites).ThenInclude(i => i.IndexAttributs)
            .Include(e => e.Methodes).ThenInclude(m => m.ParametreMethodes)
            .AsSplitQuery().FirstOrDefaultAsync(e => e.Id == entiteId && e.Module.ModeleId == modeleId, ct);

    public Task<bool> EntiteNomExisteAsync(Guid moduleId, string nomTechnique, Guid? exclureId, CancellationToken ct = default) =>
        db.Set<Entite>().AnyAsync(e => e.ModuleId == moduleId && e.NomTechnique == nomTechnique && e.Id != exclureId, ct);

    public Task<bool> EntiteADesEnfantsAsync(Guid entiteId, CancellationToken ct = default) =>
        db.Set<Entite>().AnyAsync(e => e.EntiteParentId == entiteId, ct);

    public Task<Guid?> ParentDeAsync(Guid entiteId, CancellationToken ct = default) =>
        db.Set<Entite>().AsNoTracking().Where(e => e.Id == entiteId).Select(e => e.EntiteParentId).FirstOrDefaultAsync(ct);

    public async Task<IReadOnlyList<Attribut>> ListerAttributsEntiteAsync(Guid entiteId, CancellationToken ct = default) =>
        await db.Set<Attribut>().AsNoTracking().Where(a => a.EntiteId == entiteId).OrderBy(a => a.Ordre).ThenBy(a => a.NomTechnique).ToListAsync(ct);

    public async Task<IReadOnlyList<Attribut>> ListerAttributsAssociationAsync(Guid associationId, CancellationToken ct = default) =>
        await db.Set<Attribut>().AsNoTracking().Where(a => a.AssociationId == associationId).OrderBy(a => a.Ordre).ThenBy(a => a.NomTechnique).ToListAsync(ct);

    public Task<Attribut?> ObtenirAttributEntiteAsync(Guid entiteId, Guid attributId, CancellationToken ct = default) =>
        db.Set<Attribut>().Include(a => a.IndexAttributs).FirstOrDefaultAsync(a => a.Id == attributId && a.EntiteId == entiteId, ct);

    public Task<Attribut?> ObtenirAttributAssociationAsync(Guid associationId, Guid attributId, CancellationToken ct = default) =>
        db.Set<Attribut>().Include(a => a.IndexAttributs).FirstOrDefaultAsync(a => a.Id == attributId && a.AssociationId == associationId, ct);

    public Task<bool> AttributNomExisteAsync(Guid? entiteId, Guid? associationId, string nomTechnique, Guid? exclureId, CancellationToken ct = default) =>
        db.Set<Attribut>().AnyAsync(a => a.NomTechnique == nomTechnique && a.Id != exclureId
            && (entiteId != null ? a.EntiteId == entiteId : a.AssociationId == associationId), ct);

    public async Task<IReadOnlyList<Association>> ListerAssociationsAsync(Guid modeleId, CancellationToken ct = default) =>
        await db.Set<Association>().Include(a => a.Pattes.OrderBy(p => p.Ordre)).AsSplitQuery().AsNoTracking()
            .Where(a => a.ModeleId == modeleId).OrderBy(a => a.NomTechnique).ToListAsync(ct);

    public Task<Association?> ObtenirAssociationAsync(Guid modeleId, Guid associationId, CancellationToken ct = default) =>
        db.Set<Association>().Include(a => a.Pattes.OrderBy(p => p.Ordre)).Include(a => a.Attributs).AsSplitQuery()
            .FirstOrDefaultAsync(a => a.Id == associationId && a.ModeleId == modeleId, ct);

    public Task<bool> AssociationNomExisteAsync(Guid modeleId, string nomTechnique, Guid? exclureId, CancellationToken ct = default) =>
        db.Set<Association>().AnyAsync(a => a.ModeleId == modeleId && a.NomTechnique == nomTechnique && a.Id != exclureId, ct);

    public async Task<IReadOnlyList<IndexEntite>> ListerIndexAsync(Guid entiteId, CancellationToken ct = default) =>
        await db.Set<IndexEntite>().Include(i => i.IndexAttributs.OrderBy(x => x.Ordre)).AsSplitQuery().AsNoTracking()
            .Where(i => i.EntiteId == entiteId).OrderBy(i => i.Nom).ToListAsync(ct);

    public Task<IndexEntite?> ObtenirIndexAsync(Guid entiteId, Guid indexId, CancellationToken ct = default) =>
        db.Set<IndexEntite>().Include(i => i.IndexAttributs.OrderBy(x => x.Ordre)).FirstOrDefaultAsync(i => i.Id == indexId && i.EntiteId == entiteId, ct);

    public Task<bool> IndexNomExisteAsync(Guid entiteId, string nom, Guid? exclureId, CancellationToken ct = default) =>
        db.Set<IndexEntite>().AnyAsync(i => i.EntiteId == entiteId && i.Nom == nom && i.Id != exclureId, ct);

    public async Task<IReadOnlyList<Methode>> ListerMethodesAsync(Guid entiteId, CancellationToken ct = default) =>
        await db.Set<Methode>().Include(m => m.ParametreMethodes.OrderBy(p => p.Ordre)).AsSplitQuery().AsNoTracking()
            .Where(m => m.EntiteId == entiteId).OrderBy(m => m.Ordre).ThenBy(m => m.Nom).ToListAsync(ct);

    public Task<Methode?> ObtenirMethodeAsync(Guid entiteId, Guid methodeId, CancellationToken ct = default) =>
        db.Set<Methode>().Include(m => m.ParametreMethodes.OrderBy(p => p.Ordre)).FirstOrDefaultAsync(m => m.Id == methodeId && m.EntiteId == entiteId, ct);

    public async Task<IReadOnlyDictionary<TypeLogique, string>> TypesPhysiquesAsync(CancellationToken ct = default) =>
        (await db.Set<CorrespondanceType>().AsNoTracking().Where(c => c.Cible == CibleCorrespondance.Postgresql).ToListAsync(ct))
            .ToDictionary(c => ValeurEnumSql.DepuisSql<TypeLogique>(c.TypeLogique), c => c.TypePhysique);

    public async Task<IReadOnlyList<TableBd>> ChargerMldAsync(Guid modeleId, bool suivi, CancellationToken ct = default)
    {
        var requete = db.Set<TableBd>().Include(t => t.Colonnes).AsSplitQuery().Where(t => t.ModeleId == modeleId);
        return await (suivi ? requete : requete.AsNoTracking()).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<CleEtrangere>> ChargerClesEtrangeresAsync(Guid modeleId, bool suivi, CancellationToken ct = default)
    {
        var requete = db.Set<CleEtrangere>().Include(c => c.Colonne).Include(c => c.TableReferencee).Include(c => c.ColonneReferencee)
            .Where(c => c.Table.ModeleId == modeleId);
        return await (suivi ? requete : requete.AsNoTracking()).ToListAsync(ct);
    }
}
