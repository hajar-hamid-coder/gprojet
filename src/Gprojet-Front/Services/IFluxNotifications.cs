using Gprojet.Backend.Contracts.Commun;

namespace Gprojet.Front.Services;

/// <summary>Canal temps réel des notifications (SignalR en production, factice en test).</summary>
public interface IFluxNotifications : IDisposable
{
    /// <summary>Une notification vient d'être poussée par le serveur.</summary>
    event Action<NotificationDto>? Recue;

    /// <summary>La connexion est rétablie après une coupure : des notifications ont pu être manquées.</summary>
    event Action? Reconnecte;

    Task DemarrerAsync(CancellationToken ct = default);
}
