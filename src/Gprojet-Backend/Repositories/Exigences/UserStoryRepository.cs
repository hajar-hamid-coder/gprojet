using Gprojet.Backend.Entities.Exigences;
using Microsoft.EntityFrameworkCore;

namespace Gprojet.Backend.Repositories.Exigences;

internal sealed class UserStoryRepository(GpDbContext db) : RepositoryBase<UserStory>(db), IUserStoryRepository
{
    public async Task<IReadOnlyList<UserStory>> ListerAsync(Guid projetId, Guid? exigenceId, CancellationToken ct = default) =>
        await Db.Set<UserStory>().AsNoTracking().Where(u => u.ProjetId == projetId && (exigenceId == null || u.ExigenceId == exigenceId)).OrderBy(u => u.Numero).ToListAsync(ct);

    public Task<UserStory?> ObtenirAsync(Guid projetId, Guid storyId, CancellationToken ct = default) =>
        Db.Set<UserStory>().FirstOrDefaultAsync(u => u.Id == storyId && u.ProjetId == projetId, ct);

    public async Task<IReadOnlyList<CritereAcceptation>> ListerCriteresAsync(IReadOnlyCollection<Guid> storyIds, CancellationToken ct = default) =>
        await Db.Set<CritereAcceptation>().AsNoTracking().Where(c => storyIds.Contains(c.UserStoryId)).OrderBy(c => c.Ordre).ThenBy(c => c.Id).ToListAsync(ct);

    public async Task<IReadOnlyList<CritereAcceptation>> ListerCriteresDuProjetAsync(Guid projetId, CancellationToken ct = default) =>
        await Db.Set<CritereAcceptation>().AsNoTracking().Include(c => c.UserStory).Where(c => c.UserStory.ProjetId == projetId)
            .OrderBy(c => c.UserStory.Numero).ThenBy(c => c.Ordre).ThenBy(c => c.Id).ToListAsync(ct);

    public Task<CritereAcceptation?> ObtenirCritereAsync(Guid storyId, Guid critereId, CancellationToken ct = default) =>
        Db.Set<CritereAcceptation>().FirstOrDefaultAsync(c => c.Id == critereId && c.UserStoryId == storyId, ct);

    public Task<int> CompterCriteresAsync(Guid storyId, CancellationToken ct = default) =>
        Db.Set<CritereAcceptation>().CountAsync(c => c.UserStoryId == storyId, ct);

    public async Task<int> ProchainNumeroAsync(Guid projetId, CancellationToken ct = default)
    {
        await Numerotation.VerrouillerAsync(Db, "US", projetId, ct);
        return await Db.Database.SqlQuery<int>($"""SELECT COALESCE(MAX(numero), 0) + 1 AS "Value" FROM exigences.user_story WHERE projet_id = {projetId}""").SingleAsync(ct);
    }

    public void AjouterCritere(CritereAcceptation critere) => Db.Set<CritereAcceptation>().Add(critere);

    public void SupprimerCritere(CritereAcceptation critere) => Db.Set<CritereAcceptation>().Remove(critere);
}
