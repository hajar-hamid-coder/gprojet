using Gprojet.Backend.Contracts.Commun;

namespace Gprojet.Front.Api;

/// <summary>Centre de notifications de l'agent courant (API /api/notifications).</summary>
public sealed class NotificationsApiClient(HttpClient http) : ApiClientBase(http)
{
    public async Task<PageDto<NotificationDto>> ListerAsync(int taille, CancellationToken ct = default) =>
        await GetAsync<PageDto<NotificationDto>>($"api/notifications?page=1&taille={taille}", ct) ?? new PageDto<NotificationDto>([], 0, 1, taille);

    public async Task<int> CompterNonLuesAsync(CancellationToken ct = default) =>
        (await GetAsync<CompteurNotificationsDto>("api/notifications/compteur", ct))?.NonLues ?? 0;

    public Task MarquerLueAsync(Guid id, CancellationToken ct = default) => PostAsync<object>($"api/notifications/{id}/lue", null, ct);

    public Task MarquerToutLuAsync(CancellationToken ct = default) => PostAsync<object>("api/notifications/tout-lu", null, ct);

    public async Task<IReadOnlyList<PreferenceNotificationDto>> ListerPreferencesAsync(CancellationToken ct = default) =>
        await GetAsync<List<PreferenceNotificationDto>>("api/notifications/preferences", ct) ?? [];

    public Task DefinirPreferenceAsync(string type, bool estActive, CancellationToken ct = default) =>
        PutAsync<object>($"api/notifications/preferences/{Uri.EscapeDataString(type)}", new ModifierPreferenceNotificationDto(estActive), ct);
}
