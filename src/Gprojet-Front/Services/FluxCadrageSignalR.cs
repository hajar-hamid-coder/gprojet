using Gprojet.Backend.Contracts.Cadrage;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.SignalR.Client;

namespace Gprojet.Front.Services;

/// <summary>Connexion SignalR au hub des ateliers (même origine, cookie de session du BFF) ; reconnexion automatique avec nouvelle adhésion aux groupes.</summary>
public sealed class FluxCadrageSignalR(NavigationManager navigation) : IFluxCadrage
{
    private readonly Dictionary<Guid, Guid> _sessions = [];
    private HubConnection? _connexion;

    public event Action<EvenementCadrageDto>? Recu;

    public event Action<EtatFlux>? EtatChange;

    public async Task RejoindreAsync(Guid projetId, Guid sessionId, CancellationToken ct = default)
    {
        if (_connexion is null)
        {
            _connexion = new HubConnectionBuilder().WithUrl(navigation.ToAbsoluteUri("hubs/cadrage")).WithAutomaticReconnect().Build();
            _connexion.On<EvenementCadrageDto>("Evenement", e => Recu?.Invoke(e));
            _connexion.Reconnecting += _ => { EtatChange?.Invoke(EtatFlux.Reconnexion); return Task.CompletedTask; };
            _connexion.Reconnected += async _ =>
            {
                foreach (var (session, projet) in _sessions)
                {
                    await _connexion.InvokeAsync("RejoindreSession", projet, session);
                }

                EtatChange?.Invoke(EtatFlux.Connecte);
            };
            _connexion.Closed += _ => { EtatChange?.Invoke(EtatFlux.Coupe); return Task.CompletedTask; };
        }

        if (_connexion.State == HubConnectionState.Disconnected)
        {
            await _connexion.StartAsync(ct);
        }

        await _connexion.InvokeAsync("RejoindreSession", projetId, sessionId, ct);
        _sessions[sessionId] = projetId;
        EtatChange?.Invoke(EtatFlux.Connecte);
    }

    public async Task QuitterAsync(Guid sessionId, CancellationToken ct = default)
    {
        _sessions.Remove(sessionId);
        if (_connexion is { State: HubConnectionState.Connected })
        {
            await _connexion.InvokeAsync("QuitterSession", sessionId, ct);
        }
    }

    public void Dispose() => _ = _connexion?.DisposeAsync().AsTask();
}
