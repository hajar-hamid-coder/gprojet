using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Exigences;

namespace Gprojet.Backend.Repositories.Exigences;

/// <summary>Demandes de changement d'un projet. L'appelant a déjà vérifié la visibilité du projet (périmètre).</summary>
public interface IDemandeChangementRepository
{
    Task<PageResultat<DemandeChangement>> ListerAsync(Guid projetId, StatutDemandeChangement? statut, PageRequete page, CancellationToken ct = default);

    Task<DemandeChangement?> ObtenirAsync(Guid projetId, Guid demandeId, CancellationToken ct = default);

    /// <summary>Prochain numéro DC du projet, sous verrou transactionnel (supprimées comprises).</summary>
    Task<int> ProchainNumeroAsync(Guid projetId, CancellationToken ct = default);

    void Ajouter(DemandeChangement demande);
}
