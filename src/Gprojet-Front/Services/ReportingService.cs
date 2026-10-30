using Gprojet.Backend.Contracts.Reporting;
using Gprojet.Front.Api;

namespace Gprojet.Front.Services;

/// <summary>Logique d'écran des tableaux de bord de reporting. Les erreurs d'API (<see cref="ApiException"/>) remontent à la page.</summary>
public sealed class ReportingService(ReportingApiClient api, ChargementService chargement)
{
    public async Task<TableauDeBordDirecteurDto> ObtenirTableauDirecteurAsync(Guid? entite = null, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.ObtenirTableauDirecteurAsync(entite, ct) ?? throw new ApiException(500);
    }

    public async Task<TableauDeBordDirecteurDto> ObtenirTableauDivisionAsync(Guid? entite = null, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.ObtenirTableauDivisionAsync(entite, ct) ?? throw new ApiException(500);
    }

    public async Task<TableauDeBordServiceDto> ObtenirTableauServiceAsync(CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.ObtenirTableauServiceAsync(ct) ?? throw new ApiException(500);
    }

    public async Task<TableauDeBordAgentDto> ObtenirTableauAgentAsync(CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.ObtenirTableauAgentAsync(ct) ?? throw new ApiException(500);
    }

    public async Task<byte[]> ExporterAsync(string rapport, string format, Guid? entite = null, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.ExporterAsync(rapport, format, entite, ct);
    }
}
