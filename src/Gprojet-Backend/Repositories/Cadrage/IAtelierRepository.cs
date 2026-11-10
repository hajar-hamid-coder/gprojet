using Gprojet.Backend.Entities.Cadrage;

namespace Gprojet.Backend.Repositories.Cadrage;

/// <summary>Agrégat « session d'atelier » : session, post-its et votes. L'appelant a déjà vérifié la visibilité du projet (périmètre).</summary>
public interface IAtelierRepository
{
    Task<IReadOnlyList<SessionAtelier>> ListerSessionsAsync(Guid projetId, CancellationToken ct = default);

    Task<SessionAtelier?> ObtenirSessionAsync(Guid projetId, Guid sessionId, CancellationToken ct = default);

    void AjouterSession(SessionAtelier session);

    Task<IReadOnlyList<PostIt>> ListerPostItsAsync(Guid sessionId, CancellationToken ct = default);

    Task<PostIt?> ObtenirPostItAsync(Guid sessionId, Guid postItId, CancellationToken ct = default);

    Task<int> CompterPostItsAsync(Guid sessionId, CancellationToken ct = default);

    void AjouterPostIt(PostIt postIt);

    void SupprimerPostIt(PostIt postIt);

    /// <summary>Nombre de votes par post-it de la session (post-its sans vote absents).</summary>
    Task<IReadOnlyDictionary<Guid, int>> CompterVotesParPostItAsync(Guid sessionId, CancellationToken ct = default);

    Task<int> CompterVotesDuPostItAsync(Guid postItId, CancellationToken ct = default);

    /// <summary>Post-its de la session sur lesquels l'agent a voté.</summary>
    Task<IReadOnlySet<Guid>> PostItsVotesParAsync(Guid sessionId, Guid agentId, CancellationToken ct = default);

    Task<Vote?> ObtenirVoteAsync(Guid agentId, Guid postItId, CancellationToken ct = default);

    Task<int> CompterVotesDeAgentAsync(Guid sessionId, Guid agentId, CancellationToken ct = default);

    Task<IReadOnlyList<Vote>> ListerVotesDuPostItAsync(Guid postItId, CancellationToken ct = default);

    void AjouterVote(Vote vote);

    void SupprimerVote(Vote vote);
}
