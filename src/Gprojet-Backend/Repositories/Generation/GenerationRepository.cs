using Gprojet.Backend.Common;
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

    public void AjouterExecution(ExecutionGeneration execution) => db.Add(execution);
}
