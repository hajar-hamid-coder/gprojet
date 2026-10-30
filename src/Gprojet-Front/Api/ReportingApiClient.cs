using Gprojet.Backend.Contracts.Reporting;

namespace Gprojet.Front.Api;

/// <summary>Reporting hiérarchique (API /api/reporting/...).</summary>
public sealed class ReportingApiClient(HttpClient http) : ApiClientBase(http)
{
    public Task<TableauDeBordDirecteurDto?> ObtenirTableauDirecteurAsync(CancellationToken ct = default) =>
        GetAsync<TableauDeBordDirecteurDto>("api/reporting/directeur", ct);

    /// <summary>Même forme que le tableau du Directeur : la liste « Divisions » porte alors les services de la division.</summary>
    public Task<TableauDeBordDirecteurDto?> ObtenirTableauDivisionAsync(CancellationToken ct = default) =>
        GetAsync<TableauDeBordDirecteurDto>("api/reporting/division", ct);

    public Task<TableauDeBordServiceDto?> ObtenirTableauServiceAsync(CancellationToken ct = default) =>
        GetAsync<TableauDeBordServiceDto>("api/reporting/service", ct);

    public Task<TableauDeBordAgentDto?> ObtenirTableauAgentAsync(CancellationToken ct = default) =>
        GetAsync<TableauDeBordAgentDto>("api/reporting/agent", ct);
}
