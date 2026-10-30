using Gprojet.Backend.Common;
using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Mapping.Commun;
using Gprojet.Backend.Repositories;
using Gprojet.Backend.Services.Commun;

namespace Gprojet.Backend.Orchestration.Commun;

/// <summary>Notifications de l'agent courant : jamais celles d'un autre (une notification étrangère est introuvable).</summary>
public sealed class NotificationOrchestrator(INotificationService service, ICurrentUser utilisateur, IUnitOfWork unite)
{
    public async Task<PageDto<NotificationDto>> ListerAsync(bool nonLuesSeulement, PageRequete page, CancellationToken ct = default)
    {
        var resultat = await service.ListerAsync(utilisateur.Id, nonLuesSeulement, page, ct);
        return new PageDto<NotificationDto>([.. resultat.Elements.Select(NotificationMapper.VersDto)], resultat.Total, resultat.Page, resultat.Taille);
    }

    public async Task<CompteurNotificationsDto> CompterAsync(CancellationToken ct = default) =>
        new(await service.CompterNonLuesAsync(utilisateur.Id, ct));

    public Task MarquerLueAsync(Guid id, CancellationToken ct = default) =>
        EcrireAsync(c => service.MarquerLueAsync(utilisateur.Id, id, c), ct);

    public Task MarquerToutLuAsync(CancellationToken ct = default) =>
        EcrireAsync(c => service.MarquerToutLuAsync(utilisateur.Id, c), ct);

    public async Task<IReadOnlyList<PreferenceNotificationDto>> ListerPreferencesAsync(CancellationToken ct = default) =>
        [.. (await service.ListerPreferencesAsync(utilisateur.Id, ct)).Select(p => new PreferenceNotificationDto(p.Type, p.EstActive))];

    public Task DefinirPreferenceAsync(string type, ModifierPreferenceNotificationDto dto, CancellationToken ct = default) =>
        EcrireAsync(c => service.DefinirPreferenceAsync(utilisateur.Id, type, dto.EstActive, c), ct);

    private Task EcrireAsync(Func<CancellationToken, Task> operation, CancellationToken ct) =>
        unite.ExecuterDansTransactionAsync(async c =>
        {
            await operation(c);
            await unite.CommitAsync(c);
        }, ct);
}
