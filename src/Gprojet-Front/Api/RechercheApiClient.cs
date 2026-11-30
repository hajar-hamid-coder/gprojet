using Gprojet.Backend.Contracts.Commun;

namespace Gprojet.Front.Api;

/// <summary>Recherche globale dans le périmètre de l'agent (API /api/recherche).</summary>
public sealed class RechercheApiClient(HttpClient http) : ApiClientBase(http)
{
    public async Task<IReadOnlyList<ResultatRechercheDto>> RechercherAsync(string requete, CancellationToken ct = default) =>
        await GetAsync<List<ResultatRechercheDto>>($"api/recherche?q={Uri.EscapeDataString(requete)}&limite=10", ct) ?? [];
}
