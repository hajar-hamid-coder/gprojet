using Gprojet.Backend.Contracts.Planification;

namespace Gprojet.Front.Api;

/// <summary>Phases, tâches, tickets et workflows en lecture, transition de ticket, et « mon travail » (API /api/projets/{id}/..., /api/moi, /api/planification).</summary>
public sealed class PlanificationApiClient(HttpClient http) : ApiClientBase(http)
{
    public async Task<IReadOnlyList<PhaseDto>> ListerPhasesAsync(Guid projetId, CancellationToken ct = default) =>
        await GetAsync<List<PhaseDto>>($"api/projets/{projetId}/phases", ct) ?? [];

    public async Task<IReadOnlyList<TacheDto>> ListerTachesAsync(Guid projetId, CancellationToken ct = default) =>
        await GetAsync<List<TacheDto>>($"api/projets/{projetId}/taches", ct) ?? [];

    public async Task<IReadOnlyList<TicketDto>> ListerTicketsAsync(Guid projetId, CancellationToken ct = default) =>
        await GetAsync<List<TicketDto>>($"api/projets/{projetId}/tickets", ct) ?? [];

    public async Task<IReadOnlyList<TransitionAutoriseeDto>> ListerTransitionsAutoriseesAsync(Guid projetId, CancellationToken ct = default) =>
        await GetAsync<List<TransitionAutoriseeDto>>($"api/projets/{projetId}/tickets/transitions-autorisees", ct) ?? [];

    public Task<TicketDto?> TransiterAsync(Guid projetId, Guid ticketId, TransiterTicketDto dto, CancellationToken ct = default) =>
        PostAsync<TicketDto>($"api/projets/{projetId}/tickets/{ticketId}/transition", dto, ct);

    public async Task<IReadOnlyList<WorkflowDto>> ListerWorkflowsAsync(CancellationToken ct = default) =>
        await GetAsync<List<WorkflowDto>>("api/planification/workflows", ct) ?? [];

    /// <summary>Null (204) s'il n'y a aucune tâche prête.</summary>
    public Task<MaTacheDto?> ObtenirProchaineTacheAsync(CancellationToken ct = default) => GetAsync<MaTacheDto>("api/moi/prochaine-tache", ct);

    public async Task<IReadOnlyList<TicketDto>> ListerMesTicketsAsync(CancellationToken ct = default) =>
        await GetAsync<List<TicketDto>>("api/moi/tickets", ct) ?? [];
}
