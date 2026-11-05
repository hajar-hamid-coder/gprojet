using System.Net.Http.Json;
using Gprojet.Backend.Common.Gitlab;
using Microsoft.Extensions.Options;

namespace Gprojet.Backend.Infrastructure.Gitlab;

/// <summary>Client GitLab API v4 : jeton en en-tête PRIVATE-TOKEN, pagination par X-Next-Page, nouvelle tentative sur 429.</summary>
public sealed class ClientGitlab : IClientGitlab
{
    private readonly HttpClient _http;
    private readonly GitlabOptions _options;

    public ClientGitlab(HttpClient http, IOptions<GitlabOptions> options)
    {
        _http = http;
        _options = options.Value;
        if (!string.IsNullOrWhiteSpace(_options.Url))
        {
            _http.BaseAddress = new Uri(_options.Url.TrimEnd('/') + "/api/v4/");
        }
    }

    public Task<IReadOnlyList<GitlabProjet>> ListerProjetsAsync(CancellationToken ct = default) =>
        ListerToutAsync<GitlabProjet>("projects?membership=true", ct);

    public Task<IReadOnlyList<GitlabIssue>> ListerIssuesAsync(long projetId, CancellationToken ct = default) =>
        ListerToutAsync<GitlabIssue>($"projects/{projetId}/issues", ct);

    private async Task<IReadOnlyList<T>> ListerToutAsync<T>(string chemin, CancellationToken ct)
    {
        if (_http.BaseAddress is null || string.IsNullOrWhiteSpace(_options.Jeton))
        {
            throw new GitlabException("GitLab n'est pas configuré (Gitlab:Url / Gitlab:Jeton).");
        }

        var resultat = new List<T>();
        string? page = "1";
        while (!string.IsNullOrEmpty(page))
        {
            var sep = chemin.Contains('?') ? '&' : '?';
            using var reponse = await EnvoyerAsync($"{chemin}{sep}per_page=100&page={page}", ct);
            resultat.AddRange(await reponse.Content.ReadFromJsonAsync<List<T>>(ct) ?? []);
            page = reponse.Headers.TryGetValues("X-Next-Page", out var v) ? v.FirstOrDefault() : null;
        }
        return resultat;
    }

    private async Task<HttpResponseMessage> EnvoyerAsync(string url, CancellationToken ct)
    {
        for (var tentative = 1; ; tentative++)
        {
            using var requete = new HttpRequestMessage(HttpMethod.Get, url);
            requete.Headers.Add("PRIVATE-TOKEN", _options.Jeton);
            HttpResponseMessage reponse;
            try
            {
                reponse = await _http.SendAsync(requete, ct);
            }
            catch (HttpRequestException)
            {
                // Message générique, exception d'origine non chaînée : aucune fuite d'URL ou de jeton.
                throw new GitlabException("GitLab injoignable.");
            }

            if (reponse.IsSuccessStatusCode)
            {
                return reponse;
            }

            var code = (int)reponse.StatusCode;
            var attente = reponse.Headers.RetryAfter?.Delta ?? _options.DelaiParDefaut;
            reponse.Dispose();
            if (code == 429 && tentative < _options.TentativesMax)
            {
                await Task.Delay(attente, ct);
                continue;
            }

            throw new GitlabException(code switch
            {
                401 => "Jeton GitLab refusé (401) : vérifier le jeton d'accès.",
                403 => "Accès GitLab refusé (403) : droits insuffisants du jeton.",
                404 => "Ressource GitLab introuvable (404).",
                429 => "Limite de débit GitLab atteinte (429) après plusieurs tentatives.",
                _ => $"Erreur GitLab ({code}).",
            }, code);
        }
    }
}
