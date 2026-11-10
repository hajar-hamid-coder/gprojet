using Gprojet.Backend.Contracts.Cadrage;

namespace Gprojet.Front.Services;

/// <summary>État de la connexion temps réel d'un atelier.</summary>
public enum EtatFlux
{
    Connecte,
    Reconnexion,
    Coupe,
}

/// <summary>Canal temps réel d'un atelier (SignalR en production, factice en test). Un événement par message du hub, déjà expurgé par le serveur.</summary>
public interface IFluxCadrage : IDisposable
{
    event Action<EvenementCadrageDto>? Recu;

    /// <summary>Connexion perdue (<see cref="EtatFlux.Reconnexion"/>), rétablie après nouvelle adhésion au groupe (<see cref="EtatFlux.Connecte"/> : des événements ont pu être manqués) ou abandonnée.</summary>
    event Action<EtatFlux>? EtatChange;

    /// <summary>Rejoint le groupe de la session ; le serveur refuse (HubException) si le projet est hors périmètre.</summary>
    Task RejoindreAsync(Guid projetId, Guid sessionId, CancellationToken ct = default);

    Task QuitterAsync(Guid sessionId, CancellationToken ct = default);
}
