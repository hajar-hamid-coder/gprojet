using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Commun;

namespace Gprojet.Backend.Services.Commun;

/// <summary>Abonnements d'un agent aux éléments qu'il suit. Ne valide pas la transaction.</summary>
public interface IAbonnementService
{
    /// <summary>S'abonne ; idempotent. Élément absent ou hors périmètre : IntrouvableException (404).</summary>
    Task AbonnerAsync(TypeCibleCommentaire type, Guid cibleId, Perimetre perimetre, CancellationToken ct = default);

    /// <summary>Se désabonne ; idempotent (aucun abonnement : sans effet). Ne touche qu'à l'abonnement de l'agent.</summary>
    Task DesabonnerAsync(Guid agentId, TypeCibleCommentaire type, Guid cibleId, CancellationToken ct = default);

    Task<IReadOnlyList<Abonnement>> ListerAsync(Guid agentId, CancellationToken ct = default);
}
