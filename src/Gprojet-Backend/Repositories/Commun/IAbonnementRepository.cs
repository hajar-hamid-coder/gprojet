using Gprojet.Backend.Entities.Commun;

namespace Gprojet.Backend.Repositories.Commun;

/// <summary>Repository de l'agrégat Abonnement (table commun.abonnement).</summary>
public interface IAbonnementRepository
{
    void Ajouter(Abonnement abonnement);

    void Supprimer(Abonnement abonnement);

    /// <summary>Abonnement suivi de l'agent à l'élément, s'il existe.</summary>
    Task<Abonnement?> ObtenirAsync(Guid agentId, TypeCibleCommentaire type, Guid cibleId, CancellationToken ct = default);

    /// <summary>Abonnements de l'agent, sans suivi, les plus récents d'abord.</summary>
    Task<IReadOnlyList<Abonnement>> ListerDeAgentAsync(Guid agentId, CancellationToken ct = default);

    /// <summary>Agents actifs abonnés à l'élément.</summary>
    Task<IReadOnlyList<Guid>> ListerAbonnesActifsAsync(TypeCibleCommentaire type, Guid cibleId, CancellationToken ct = default);
}
