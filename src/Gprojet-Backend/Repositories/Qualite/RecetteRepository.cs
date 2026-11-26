using Gprojet.Backend.Entities.Deploiement;
using Gprojet.Backend.Entities.Qualite;
using Microsoft.EntityFrameworkCore;

namespace Gprojet.Backend.Repositories.Qualite;

internal sealed class RecetteRepository(GpDbContext db) : IRecetteRepository
{
    public async Task<IReadOnlyList<PlanTest>> ListerPlansAsync(Guid projetId, CancellationToken ct = default) =>
        await db.Set<PlanTest>().AsNoTracking().Where(p => p.ProjetId == projetId).OrderBy(p => p.Numero).ToListAsync(ct);

    public async Task<IReadOnlyDictionary<Guid, int>> CompterCasParPlanAsync(Guid projetId, CancellationToken ct = default) =>
        await db.Set<CasTest>().AsNoTracking().Where(c => c.ProjetId == projetId).GroupBy(c => c.PlanTestId)
            .Select(g => new { g.Key, N = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.N, ct);

    public Task<PlanTest?> ObtenirPlanAsync(Guid projetId, Guid planId, CancellationToken ct = default) =>
        db.Set<PlanTest>().FirstOrDefaultAsync(p => p.Id == planId && p.ProjetId == projetId, ct);

    public async Task<IReadOnlyList<CasTest>> ListerCasAsync(Guid projetId, Guid planId, CancellationToken ct = default) =>
        await db.Set<CasTest>().AsNoTracking().Where(c => c.ProjetId == projetId && c.PlanTestId == planId).OrderBy(c => c.Numero).ToListAsync(ct);

    public Task<CasTest?> ObtenirCasAsync(Guid projetId, Guid casId, CancellationToken ct = default) =>
        db.Set<CasTest>().FirstOrDefaultAsync(c => c.Id == casId && c.ProjetId == projetId, ct);

    public async Task<HashSet<Guid>> CriteresDejaCouvertsAsync(Guid planId, CancellationToken ct = default) =>
        [.. await db.Set<CasTest>().AsNoTracking().Where(c => c.PlanTestId == planId && c.CritereAcceptationId != null).Select(c => c.CritereAcceptationId!.Value).ToListAsync(ct)];

    public async Task<IReadOnlyList<CampagneTest>> ListerCampagnesAsync(Guid projetId, Guid? planId, CancellationToken ct = default) =>
        await db.Set<CampagneTest>().AsNoTracking().Where(c => c.ProjetId == projetId && (planId == null || c.PlanTestId == planId)).OrderBy(c => c.Numero).ToListAsync(ct);

    public Task<CampagneTest?> ObtenirCampagneAsync(Guid projetId, Guid campagneId, CancellationToken ct = default) =>
        db.Set<CampagneTest>().Include(c => c.Environnement).FirstOrDefaultAsync(c => c.Id == campagneId && c.ProjetId == projetId, ct);

    public async Task<IReadOnlyList<ExecutionTest>> ListerExecutionsAsync(Guid campagneId, CancellationToken ct = default) =>
        await db.Set<ExecutionTest>().AsNoTracking().Where(e => e.CampagneId == campagneId).OrderBy(e => e.CasTest.Numero).ThenBy(e => e.Id).ToListAsync(ct);

    public async Task<IReadOnlyList<ExecutionTest>> ListerExecutionsEnAttenteAsync(Guid campagneId, CancellationToken ct = default) =>
        await db.Set<ExecutionTest>().Where(e => e.CampagneId == campagneId && e.Statut == StatutExecutionTest.NonExecute).ToListAsync(ct);

    public Task<ExecutionTest?> ObtenirExecutionAsync(Guid campagneId, Guid executionId, CancellationToken ct = default) =>
        db.Set<ExecutionTest>().Include(e => e.CasTest).FirstOrDefaultAsync(e => e.Id == executionId && e.CampagneId == campagneId, ct);

    public async Task<IReadOnlyList<CasTest>> ListerCasActifsAvecExigenceAsync(Guid projetId, CancellationToken ct = default) =>
        await db.Set<CasTest>().AsNoTracking().Include(c => c.Exigence).Where(c => c.ProjetId == projetId && c.Statut == StatutCasTest.Actif && c.PlanTest.Statut != StatutPlanTest.Archive).ToListAsync(ct);

    public async Task<IReadOnlyDictionary<Guid, StatutExecutionTest>> DerniersResultatsAsync(Guid projetId, CancellationToken ct = default)
    {
        // shortcut: dernier résultat déterminé en mémoire ; à passer en requête SQL (DISTINCT ON) si un projet dépasse quelques dizaines de milliers d'exécutions.
        var lignes = await db.Set<ExecutionTest>().AsNoTracking()
            .Where(e => e.CasTest.ProjetId == projetId && e.Statut != StatutExecutionTest.NonExecute)
            .Select(e => new { e.CasTestId, e.Statut, e.ExecuteLe, e.Id }).ToListAsync(ct);
        return lignes.GroupBy(l => l.CasTestId).ToDictionary(g => g.Key, g => g.OrderByDescending(l => l.ExecuteLe).ThenByDescending(l => l.Id).First().Statut);
    }

    public Task<bool> EnvironnementDuProjetAsync(Guid projetId, Guid environnementId, CancellationToken ct = default) =>
        db.Set<Environnement>().AnyAsync(e => e.Id == environnementId && e.ProjetId == projetId, ct);

    public Task<int> ProchainNumeroPlanAsync(Guid projetId, CancellationToken ct = default) => ProchainAsync("PT", "plan_test", projetId, ct);

    public Task<int> ProchainNumeroCasAsync(Guid projetId, CancellationToken ct = default) => ProchainAsync("CT", "cas_test", projetId, ct);

    public Task<int> ProchainNumeroCampagneAsync(Guid projetId, CancellationToken ct = default) => ProchainAsync("CAM", "campagne_test", projetId, ct);

    public void AjouterPlan(PlanTest plan) => db.Set<PlanTest>().Add(plan);

    public void AjouterCas(CasTest cas) => db.Set<CasTest>().Add(cas);

    public void AjouterCampagne(CampagneTest campagne) => db.Set<CampagneTest>().Add(campagne);

    public void AjouterExecution(ExecutionTest execution) => db.Set<ExecutionTest>().Add(execution);

    // SQL brut : le filtre global est_supprime ne doit pas s'appliquer ; le nom de table vient d'une constante interne (jamais d'une saisie).
    private async Task<int> ProchainAsync(string prefixe, string table, Guid projetId, CancellationToken ct)
    {
        await Numerotation.VerrouillerAsync(db, prefixe, projetId, ct);
#pragma warning disable EF1002
        return await db.Database.SqlQueryRaw<int>($"SELECT COALESCE(MAX(numero), 0) + 1 AS \"Value\" FROM qualite.{table} WHERE projet_id = {{0}}", projetId).SingleAsync(ct);
#pragma warning restore EF1002
    }
}
