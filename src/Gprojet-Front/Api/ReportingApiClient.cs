using Gprojet.Backend.Contracts.Reporting;

namespace Gprojet.Front.Api;

/// <summary>Reporting hiérarchique (API /api/reporting/...).</summary>
public sealed class ReportingApiClient(HttpClient http) : ApiClientBase(http)
{
    public Task<TableauDeBordDirecteurDto?> ObtenirTableauDirecteurAsync(CancellationToken ct = default) =>
        GetAsync<TableauDeBordDirecteurDto>("api/reporting/directeur", ct);
}
