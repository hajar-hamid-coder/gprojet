using Gprojet.Backend.Contracts.Commun;
using Gprojet.Front.Services;

namespace Gprojet.Front.Tests;

/// <summary>Flux temps réel factice : le test pousse lui-même les notifications.</summary>
internal sealed class FluxNotificationsDeTest : IFluxNotifications
{
    public event Action<NotificationDto>? Recue;

    public event Action? Reconnecte;

    public Task DemarrerAsync(CancellationToken ct = default) => Task.CompletedTask;

    public void Pousser(NotificationDto notification) => Recue?.Invoke(notification);

    public void SimulerReconnexion() => Reconnecte?.Invoke();

    public void Dispose()
    {
    }
}
