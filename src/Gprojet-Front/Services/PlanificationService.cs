using Gprojet.Backend.Contracts.Planification;
using Gprojet.Front.Api;
using Gprojet.Front.Models.Planification;

namespace Gprojet.Front.Services;

/// <summary>Logique d'écran de la planification d'un projet et de « mon travail ». Les erreurs d'API (<see cref="ApiException"/>) remontent à la page.</summary>
public sealed class PlanificationService(PlanificationApiClient api, ChargementService chargement)
{
    public async Task<PlanProjet> ChargerAsync(Guid projetId, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        var phases = api.ListerPhasesAsync(projetId, ct);
        var taches = api.ListerTachesAsync(projetId, ct);
        var tickets = api.ListerTicketsAsync(projetId, ct);
        var workflows = api.ListerWorkflowsAsync(ct);
        var transitions = api.ListerTransitionsAutoriseesAsync(projetId, ct);
        return new PlanProjet(await phases, await taches, await tickets, await workflows, await transitions);
    }

    public async Task<TicketDto> TransiterAsync(Guid projetId, TicketDto ticket, Guid statutVersId, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.TransiterAsync(projetId, ticket.Id, new TransiterTicketDto(statutVersId, ticket.Version), ct) ?? ticket;
    }

    public async Task<MonTravail> ChargerMonTravailAsync(CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        var prochaine = api.ObtenirProchaineTacheAsync(ct);
        var tickets = api.ListerMesTicketsAsync(ct);
        var workflows = api.ListerWorkflowsAsync(ct);
        return new MonTravail(await prochaine, await tickets, (await workflows).SelectMany(w => w.Statuts).ToDictionary(s => s.Id));
    }
}
