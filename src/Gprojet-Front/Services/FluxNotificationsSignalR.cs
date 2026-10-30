using Gprojet.Backend.Contracts.Commun;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.SignalR.Client;

namespace Gprojet.Front.Services;

/// <summary>Connexion SignalR au hub du backend (même origine, cookie de session du BFF) ; reconnexion automatique.</summary>
public sealed class FluxNotificationsSignalR(NavigationManager navigation) : IFluxNotifications
{
    private HubConnection? _connexion;

    public event Action<NotificationDto>? Recue;

    public event Action? Reconnecte;

    public async Task DemarrerAsync(CancellationToken ct = default)
    {
        if (_connexion is not null)
        {
            return;
        }

        _connexion = new HubConnectionBuilder().WithUrl(navigation.ToAbsoluteUri("hubs/notifications")).WithAutomaticReconnect().Build();
        _connexion.On<NotificationDto>("Notification", n => Recue?.Invoke(n));
        _connexion.Reconnected += _ => { Reconnecte?.Invoke(); return Task.CompletedTask; };
        await _connexion.StartAsync(ct);
    }

    public void Dispose() => _ = _connexion?.DisposeAsync().AsTask();
}
