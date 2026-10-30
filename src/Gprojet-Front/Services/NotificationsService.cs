using Gprojet.Backend.Contracts.Commun;
using Gprojet.Front.Api;

namespace Gprojet.Front.Services;

public enum EtatNotifications
{
    Initial,
    Chargement,
    Pret,
    Erreur,
}

/// <summary>
/// État du centre de notifications, partagé par la cloche et le panneau : liste récente, compteur non lu (source de vérité : l'API,
/// incrémenté localement à chaque message temps réel) et préférences. Un flux temps réel indisponible laisse le centre utilisable.
/// </summary>
public sealed class NotificationsService(NotificationsApiClient api, IFluxNotifications flux) : IDisposable
{
    public const int TaillePage = 20;

    private bool _demarre;
    private List<NotificationDto> _liste = [];

    public EtatNotifications Etat { get; private set; }

    public int NonLues { get; private set; }

    public IReadOnlyList<NotificationDto> Liste => _liste;

    public IReadOnlyList<PreferenceNotificationDto> Preferences { get; private set; } = [];

    public event Action? Changed;

    public async Task DemarrerAsync(CancellationToken ct = default)
    {
        if (_demarre)
        {
            return;
        }

        _demarre = true;
        flux.Recue += SurRecue;
        flux.Reconnecte += SurReconnexion;
        await ChargerAsync(ct);
        try
        {
            await flux.DemarrerAsync(ct);
        }
        catch (Exception e) when (e is HttpRequestException or InvalidOperationException or TaskCanceledException)
        {
            // Sans temps réel (serveur arrêté, session expirée) les données REST restent affichées.
        }
    }

    public async Task ChargerAsync(CancellationToken ct = default)
    {
        Etat = EtatNotifications.Chargement;
        Changed?.Invoke();
        try
        {
            var page = await api.ListerAsync(TaillePage, ct);
            _liste = [.. page.Elements];
            NonLues = await api.CompterNonLuesAsync(ct);
            Etat = EtatNotifications.Pret;
        }
        catch (Exception e) when (e is ApiException or HttpRequestException)
        {
            Etat = EtatNotifications.Erreur;
        }

        Changed?.Invoke();
    }

    public async Task MarquerLueAsync(Guid id, CancellationToken ct = default)
    {
        var courante = _liste.FirstOrDefault(n => n.Id == id);
        if (courante is null || courante.EstLue)
        {
            return;
        }

        await api.MarquerLueAsync(id, ct);
        _liste[_liste.IndexOf(courante)] = courante with { EstLue = true };
        NonLues = Math.Max(0, NonLues - 1);
        Changed?.Invoke();
    }

    public async Task MarquerToutLuAsync(CancellationToken ct = default)
    {
        await api.MarquerToutLuAsync(ct);
        _liste = [.. _liste.Select(n => n with { EstLue = true })];
        NonLues = 0;
        Changed?.Invoke();
    }

    public async Task ChargerPreferencesAsync(CancellationToken ct = default)
    {
        Preferences = await api.ListerPreferencesAsync(ct);
        Changed?.Invoke();
    }

    public async Task DefinirPreferenceAsync(string type, bool estActive, CancellationToken ct = default)
    {
        await api.DefinirPreferenceAsync(type, estActive, ct);
        Preferences = [.. Preferences.Select(p => p.Type == type ? p with { EstActive = estActive } : p)];
        Changed?.Invoke();
    }

    private void SurRecue(NotificationDto notification)
    {
        if (_liste.Any(n => n.Id == notification.Id))
        {
            return;
        }

        _liste.Insert(0, notification);
        if (_liste.Count > TaillePage)
        {
            _liste.RemoveAt(_liste.Count - 1);
        }

        if (!notification.EstLue)
        {
            NonLues++;
        }

        Changed?.Invoke();
    }

    private void SurReconnexion() => _ = ChargerAsync();

    public void Dispose()
    {
        flux.Recue -= SurRecue;
        flux.Reconnecte -= SurReconnexion;
        flux.Dispose();
    }
}
