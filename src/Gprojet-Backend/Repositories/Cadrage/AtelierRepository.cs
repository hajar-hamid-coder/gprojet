using Gprojet.Backend.Entities.Cadrage;
using Microsoft.EntityFrameworkCore;

namespace Gprojet.Backend.Repositories.Cadrage;

internal sealed class AtelierRepository(GpDbContext db) : IAtelierRepository
{
    public async Task<IReadOnlyList<SessionAtelier>> ListerSessionsAsync(Guid projetId, CancellationToken ct = default) =>
        await db.Set<SessionAtelier>().AsNoTracking().Where(s => s.ProjetId == projetId)
            .OrderByDescending(s => s.Id).ToListAsync(ct);

    public Task<SessionAtelier?> ObtenirSessionAsync(Guid projetId, Guid sessionId, CancellationToken ct = default) =>
        db.Set<SessionAtelier>().FirstOrDefaultAsync(s => s.Id == sessionId && s.ProjetId == projetId, ct);

    public void AjouterSession(SessionAtelier session) => db.Set<SessionAtelier>().Add(session);

    public async Task<IReadOnlyList<PostIt>> ListerPostItsAsync(Guid sessionId, CancellationToken ct = default) =>
        await db.Set<PostIt>().AsNoTracking().Include(p => p.Auteur).Where(p => p.SessionId == sessionId).OrderBy(p => p.Id).ToListAsync(ct);

    public Task<PostIt?> ObtenirPostItAsync(Guid sessionId, Guid postItId, CancellationToken ct = default) =>
        db.Set<PostIt>().Include(p => p.Auteur).FirstOrDefaultAsync(p => p.Id == postItId && p.SessionId == sessionId, ct);

    public Task<int> CompterPostItsAsync(Guid sessionId, CancellationToken ct = default) =>
        db.Set<PostIt>().CountAsync(p => p.SessionId == sessionId, ct);

    public void AjouterPostIt(PostIt postIt) => db.Set<PostIt>().Add(postIt);

    public void SupprimerPostIt(PostIt postIt) => db.Set<PostIt>().Remove(postIt);

    public async Task<IReadOnlyDictionary<Guid, int>> CompterVotesParPostItAsync(Guid sessionId, CancellationToken ct = default) =>
        await db.Set<Vote>().AsNoTracking().Where(v => v.PostIt!.SessionId == sessionId)
            .GroupBy(v => v.PostItId!.Value).Select(g => new { g.Key, N = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.N, ct);

    public Task<int> CompterVotesDuPostItAsync(Guid postItId, CancellationToken ct = default) =>
        db.Set<Vote>().CountAsync(v => v.PostItId == postItId, ct);

    public async Task<IReadOnlySet<Guid>> PostItsVotesParAsync(Guid sessionId, Guid agentId, CancellationToken ct = default) =>
        (await db.Set<Vote>().AsNoTracking().Where(v => v.AgentId == agentId && v.PostIt!.SessionId == sessionId)
            .Select(v => v.PostItId!.Value).ToListAsync(ct)).ToHashSet();

    public Task<Vote?> ObtenirVoteAsync(Guid agentId, Guid postItId, CancellationToken ct = default) =>
        db.Set<Vote>().FirstOrDefaultAsync(v => v.AgentId == agentId && v.PostItId == postItId, ct);

    public Task<int> CompterVotesDeAgentAsync(Guid sessionId, Guid agentId, CancellationToken ct = default) =>
        db.Set<Vote>().CountAsync(v => v.AgentId == agentId && v.PostIt!.SessionId == sessionId, ct);

    public async Task<IReadOnlyList<Vote>> ListerVotesDuPostItAsync(Guid postItId, CancellationToken ct = default) =>
        await db.Set<Vote>().Where(v => v.PostItId == postItId).ToListAsync(ct);

    public void AjouterVote(Vote vote) => db.Set<Vote>().Add(vote);

    public void SupprimerVote(Vote vote) => db.Set<Vote>().Remove(vote);
}
