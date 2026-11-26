using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Serialization;
using Gprojet.Backend.Common.Qualite;
using Microsoft.Extensions.Options;

namespace Gprojet.Backend.Infrastructure.Qualite;

/// <summary>Client SonarQube (api/measures/component) : le jeton passe en authentification Basic (jeton comme identifiant, mot de passe vide).</summary>
public sealed class ClientSonarQube : IClientSonarQube
{
    private const string Metriques = "coverage,sqale_index,bugs,vulnerabilities,code_smells,alert_status";

    private readonly HttpClient _http;

    public ClientSonarQube(HttpClient http, IOptions<SonarOptions> options)
    {
        _http = http;
        var o = options.Value;
        if (!string.IsNullOrWhiteSpace(o.Url))
        {
            _http.BaseAddress = new Uri(o.Url.TrimEnd('/') + "/");
            if (!string.IsNullOrWhiteSpace(o.Jeton))
            {
                _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", Convert.ToBase64String(Encoding.UTF8.GetBytes(o.Jeton + ":")));
            }
        }
    }

    public bool EstConfigure => _http.BaseAddress is not null;

    public async Task<MesuresSonar?> LireMesuresAsync(string cleProjet, CancellationToken ct = default)
    {
        if (!EstConfigure)
        {
            throw new SonarException("SonarQube n'est pas configuré (Sonar:Url).");
        }

        HttpResponseMessage reponse;
        try
        {
            reponse = await _http.GetAsync($"api/measures/component?component={Uri.EscapeDataString(cleProjet)}&metricKeys={Metriques}", ct);
        }
        catch (HttpRequestException)
        {
            // Message générique : aucune fuite d'URL ou de jeton.
            throw new SonarException("SonarQube injoignable.");
        }

        using (reponse)
        {
            if (reponse.StatusCode == HttpStatusCode.NotFound)
            {
                return null;
            }

            if (!reponse.IsSuccessStatusCode)
            {
                throw new SonarException($"SonarQube a répondu {(int)reponse.StatusCode}.");
            }

            var mesures = (await reponse.Content.ReadFromJsonAsync<Reponse>(ct))?.Component?.Measures ?? [];
            string? V(string metrique) => mesures.FirstOrDefault(m => m.Metric == metrique)?.Value;
            int? Entier(string metrique) => int.TryParse(V(metrique), out var n) ? n : null;
            return new MesuresSonar(
                decimal.TryParse(V("coverage"), System.Globalization.CultureInfo.InvariantCulture, out var c) ? c : null,
                Entier("sqale_index"), Entier("bugs"), Entier("vulnerabilities"), Entier("code_smells"), V("alert_status"));
        }
    }

    private sealed record Reponse([property: JsonPropertyName("component")] Composant? Component);

    private sealed record Composant([property: JsonPropertyName("measures")] List<Mesure>? Measures);

    private sealed record Mesure([property: JsonPropertyName("metric")] string Metric, [property: JsonPropertyName("value")] string? Value);
}
