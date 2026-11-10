using Gprojet.Backend.Entities.Exigences;

namespace Gprojet.Backend.Repositories.Exigences;

/// <summary>Règles de gestion d'un projet. L'appelant a déjà vérifié la visibilité du projet (périmètre).</summary>
public interface IRegleGestionRepository
{
    Task<IReadOnlyList<RegleGestion>> ListerAsync(Guid projetId, CancellationToken ct = default);

    Task<RegleGestion?> ObtenirAsync(Guid projetId, Guid regleId, CancellationToken ct = default);

    /// <summary>Prochain numéro RG du projet, sous verrou transactionnel (supprimées comprises).</summary>
    Task<int> ProchainNumeroAsync(Guid projetId, CancellationToken ct = default);

    void Ajouter(RegleGestion regle);

    void Supprimer(RegleGestion regle);
}
