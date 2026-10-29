using Gprojet.Backend.Common;
using Gprojet.Backend.Contracts.Planification;
using Gprojet.Backend.Mapping.Planification;
using Gprojet.Backend.Repositories.Planification;
using Gprojet.Backend.Services.Planification;

namespace Gprojet.Backend.Orchestration.Planification;

/// <summary>Lectures « mon travail » (H-108) : prochaine tâche prête et tickets ouverts de l'utilisateur courant, limités à son périmètre de lecture.</summary>
public sealed class MoiOrchestrator(
    ITacheRepository taches,
    ITicketRepository tickets,
    IProchaineTacheService prochaine,
    IPerimetreCourant perimetre,
    ICurrentUser utilisateur)
{
    public async Task<MaTacheDto?> ProchaineTacheAsync(CancellationToken ct = default)
    {
        var candidates = await taches.ListerAFaireDuResponsableAsync(utilisateur.Id, await perimetre.ObtenirAsync(ct), ct);
        return await prochaine.ChoisirAsync(candidates, ct) is { } t ? new MaTacheDto(TacheMapper.VersDto(t), t.Projet.Code) : null;
    }

    public async Task<IReadOnlyList<TicketDto>> MesTicketsAsync(CancellationToken ct = default) =>
        [.. (await tickets.ListerOuvertsDeLAssigneAsync(utilisateur.Id, await perimetre.ObtenirAsync(ct), ct)).Select(TicketMapper.VersDto)];
}
