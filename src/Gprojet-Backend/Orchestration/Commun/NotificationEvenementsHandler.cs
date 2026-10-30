using Gprojet.Backend.Common.Evenements;
using Gprojet.Backend.Entities.Commun;
using Gprojet.Backend.Mapping.Commun;
using Gprojet.Backend.Repositories;
using Gprojet.Backend.Services.Commun;

namespace Gprojet.Backend.Orchestration.Commun;

/// <summary>
/// Transforme les événements de domaine en notifications : écriture en base (transaction propre, l'événement est déjà validé)
/// puis diffusion temps réel au destinataire. La diffusion est un « au mieux » : la notification reste lisible via l'API.
/// </summary>
public sealed class NotificationEvenementsHandler(INotificationService service, IUnitOfWork unite, INotificationDiffuseur diffuseur) : IGestionnaireEvenement
{
    public async Task TraiterAsync(IEvenementDomaine evenement, CancellationToken ct = default)
    {
        IReadOnlyList<Notification> creees = [];
        await unite.ExecuterDansTransactionAsync(async c =>
        {
            creees = await service.CreerPourAsync(evenement, c);
            if (creees.Count > 0)
            {
                await unite.CommitAsync(c);
            }
        }, ct);

        foreach (var n in creees)
        {
            await diffuseur.DiffuserAsync(n.DestinataireId, NotificationMapper.VersDto(n), ct);
        }
    }
}
