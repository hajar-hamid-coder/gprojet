using Gprojet.Backend.Contracts.Reporting;

namespace Gprojet.Front.Api;

/// <summary>Reporting hiérarchique (API /api/reporting/...).</summary>
public sealed class ReportingApiClient(HttpClient http) : ApiClientBase(http)
{
    public Task<TableauDeBordDirecteurDto?> ObtenirTableauDirecteurAsync(Guid? entite = null, CancellationToken ct = default) =>
        GetAsync<TableauDeBordDirecteurDto>("api/reporting/directeur" + Filtre(entite), ct);

    /// <summary>Même forme que le tableau du Directeur : la liste « Divisions » porte alors les services de la division.</summary>
    public Task<TableauDeBordDirecteurDto?> ObtenirTableauDivisionAsync(Guid? entite = null, CancellationToken ct = default) =>
        GetAsync<TableauDeBordDirecteurDto>("api/reporting/division" + Filtre(entite), ct);

    private static string Filtre(Guid? entite) => entite is { } id ? "?entite=" + id : "";

    /// <summary>Fichier Excel (<c>xlsx</c>) ou PDF (<c>pdf</c>) du tableau « directeur », « division », « service » ou « agent ».</summary>
    public Task<byte[]> ExporterAsync(string rapport, string format, Guid? entite = null, CancellationToken ct = default) =>
        TelechargerAsync($"api/reporting/export/{rapport}?format={format}" + (entite is { } id ? "&entite=" + id : ""), ct);

    public Task<TableauDeBordServiceDto?> ObtenirTableauServiceAsync(CancellationToken ct = default) =>
        GetAsync<TableauDeBordServiceDto>("api/reporting/service", ct);

    public Task<TableauDeBordAgentDto?> ObtenirTableauAgentAsync(CancellationToken ct = default) =>
        GetAsync<TableauDeBordAgentDto>("api/reporting/agent", ct);
}
