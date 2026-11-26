using Gprojet.Backend.Entities.Exigences;

namespace Gprojet.Backend.Repositories.Exigences;

/// <summary>User stories et critères d'acceptation d'un projet. L'appelant a déjà vérifié la visibilité du projet (périmètre).</summary>
public interface IUserStoryRepository
{
    Task<IReadOnlyList<UserStory>> ListerAsync(Guid projetId, Guid? exigenceId, CancellationToken ct = default);

    Task<UserStory?> ObtenirAsync(Guid projetId, Guid storyId, CancellationToken ct = default);

    Task<IReadOnlyList<CritereAcceptation>> ListerCriteresAsync(IReadOnlyCollection<Guid> storyIds, CancellationToken ct = default);

    /// <summary>Tous les critères d'acceptation des user stories du projet, avec leur story, par numéro de story puis ordre.</summary>
    Task<IReadOnlyList<CritereAcceptation>> ListerCriteresDuProjetAsync(Guid projetId, CancellationToken ct = default);

    Task<CritereAcceptation?> ObtenirCritereAsync(Guid storyId, Guid critereId, CancellationToken ct = default);

    Task<int> CompterCriteresAsync(Guid storyId, CancellationToken ct = default);

    /// <summary>Prochain numéro US du projet, sous verrou transactionnel (supprimées comprises).</summary>
    Task<int> ProchainNumeroAsync(Guid projetId, CancellationToken ct = default);

    void Ajouter(UserStory story);

    void Supprimer(UserStory story);

    void AjouterCritere(CritereAcceptation critere);

    void SupprimerCritere(CritereAcceptation critere);
}
