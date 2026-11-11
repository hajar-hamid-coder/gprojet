using Gprojet.Backend.Common;
using Gprojet.Backend.Entities;
using Gprojet.Backend.Entities.Conception;
using Gprojet.Backend.Entities.Modelisation;
using Microsoft.EntityFrameworkCore;

namespace Gprojet.Backend.Repositories.Generation;

internal sealed class GenerationRepository(GpDbContext db) : IGenerationRepository
{
    public Task<ConfigGeneration?> ObtenirConfigAsync(Guid projetId, CancellationToken ct = default) =>
        db.Set<ConfigGeneration>().AsNoTracking().FirstOrDefaultAsync(c => c.ProjetId == projetId, ct);

    public async Task<IReadOnlyList<TemplateGeneration>> ListerTemplatesAsync(Guid? configId, CancellationToken ct = default) =>
        await db.Set<TemplateGeneration>().AsNoTracking().Where(t => t.ConfigId == null || t.ConfigId == configId).ToListAsync(ct);

    public async Task<IReadOnlyDictionary<TypeLogique, string>> CorrespondancesAsync(CibleCorrespondance cible, CancellationToken ct = default) =>
        (await db.Set<CorrespondanceType>().AsNoTracking().Where(c => c.Cible == cible).ToListAsync(ct))
            .ToDictionary(c => ValeurEnumSql.DepuisSql<TypeLogique>(c.TypeLogique), c => c.TypePhysique);

    public async Task<IReadOnlyList<Ecran>> ListerEcransAsync(Guid projetId, CancellationToken ct = default) =>
        await db.Set<Ecran>().AsNoTracking().Where(e => e.ProjetId == projetId && e.EntiteId != null)
            .Include(e => e.Champs.OrderBy(c => c.Ordre)).ThenInclude(c => c.Attribut)
            .Include(e => e.Actions.OrderBy(a => a.Ordre))
            .OrderBy(e => e.Numero).AsSplitQuery().ToListAsync(ct);

    public void AjouterExecution(ExecutionGeneration execution) => db.Add(execution);

    public void Ajouter(EntiteAuditable entite) => db.Add(entite);

    public void Supprimer(EntiteAuditable entite) => db.Remove(entite);

    public void AppliquerVersionAttendue(EntiteAuditable entite, uint version) =>
        db.Entry(entite).Property(e => e.VersionLigne).OriginalValue = version;

    public Task<ConfigGeneration?> ObtenirConfigSuivieAsync(Guid projetId, CancellationToken ct = default) =>
        db.Set<ConfigGeneration>().FirstOrDefaultAsync(c => c.ProjetId == projetId, ct);

    public Task<TemplateGeneration?> ObtenirSurchargeSuivieAsync(Guid configId, string nom, CancellationToken ct = default) =>
        db.Set<TemplateGeneration>().Where(t => t.ConfigId == configId && t.Nom == nom).OrderByDescending(t => t.Version).FirstOrDefaultAsync(ct);

    public async Task<PageResultat<ExecutionGenerationResume>> ListerExecutionsAsync(Guid projetId, Guid? modeleId, PageRequete page, CancellationToken ct = default)
    {
        var requete = db.Set<ExecutionGeneration>().AsNoTracking().Where(e => e.Modele.ProjetId == projetId && (modeleId == null || e.ModeleId == modeleId));
        var total = await requete.CountAsync(ct);
        var elements = await requete.OrderByDescending(e => e.DateExecution).ThenByDescending(e => e.Id).Skip(page.Decalage).Take(page.Taille)
            .Select(e => new ExecutionGenerationResume(e.Id, e.ModeleId, e.VersionModele, e.LanceurId, e.Lanceur.Prenom + " " + e.Lanceur.Nom,
                e.DateExecution, e.Statut, e.NbFichiers, e.Rapport))
            .ToListAsync(ct);
        return new PageResultat<ExecutionGenerationResume>(elements, total, page.Page, page.Taille);
    }
}
