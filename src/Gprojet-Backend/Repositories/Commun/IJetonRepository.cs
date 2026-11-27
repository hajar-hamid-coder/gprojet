using Gprojet.Backend.Entities.Commun;

namespace Gprojet.Backend.Repositories.Commun;

/// <summary>Repository de l'agrégat jeton d'accès personnel (table commun.jeton_acces).</summary>
public interface IJetonRepository
{
    void Ajouter(JetonAcces jeton);

    /// <summary>Jeton de l'agent, suivi ; null s'il est absent ou d'un autre agent.</summary>
    Task<JetonAcces?> ObtenirAsync(Guid agentId, Guid jetonId, CancellationToken ct = default);

    /// <summary>Authentification : jeton portant cette empreinte, avec son agent (matricule), sans suivi ; null si inconnu ou agent supprimé.</summary>
    Task<JetonAcces?> ObtenirParEmpreinteAsync(string empreinte, CancellationToken ct = default);

    /// <summary>Jetons de l'agent, les plus récents d'abord, sans suivi.</summary>
    Task<IReadOnlyList<JetonAcces>> ListerDeAgentAsync(Guid agentId, CancellationToken ct = default);

    /// <summary>Jetons de l'agent ni révoqués ni expirés à <paramref name="maintenant"/>.</summary>
    Task<int> CompterActifsAsync(Guid agentId, DateTimeOffset maintenant, CancellationToken ct = default);
}
