using Gprojet.Backend.Entities.Cadrage;

namespace Gprojet.Backend.Repositories.Cadrage;

/// <summary>Idées de cadrage d'un projet. L'appelant a déjà vérifié la visibilité du projet (périmètre).</summary>
public interface IIdeeRepository
{
    Task<IReadOnlyList<Idee>> ListerAsync(Guid projetId, CancellationToken ct = default);

    Task<Idee?> ObtenirAsync(Guid projetId, Guid ideeId, CancellationToken ct = default);

    /// <summary>Prochain numéro IDE du projet, sous verrou transactionnel (supprimées comprises : l'index d'unicité les compte).</summary>
    Task<int> ProchainNumeroAsync(Guid projetId, CancellationToken ct = default);

    void Ajouter(Idee idee);

    void Supprimer(Idee idee);
}
