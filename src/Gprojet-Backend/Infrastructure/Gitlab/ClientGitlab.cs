using System.Net.Http.Json;
using System.Text.Json;
using Gprojet.Backend.Common.Gitlab;
using Microsoft.Extensions.Options;

namespace Gprojet.Backend.Infrastructure.Gitlab;

/// <summary>Client GitLab API v4 : jeton en en-tête PRIVATE-TOKEN, pagination par X-Next-Page, nouvelle tentative sur 429 (requête alors non traitée, donc rejouable même en écriture).</summary>
public sealed class ClientGitlab : IClientGitlab
{
    // L'API GitLab répond en snake_case (path_with_namespace, web_url…).
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower };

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

    public bool EstConfigure => _http.BaseAddress is not null && !string.IsNullOrWhiteSpace(_options.Jeton);

    public Task<IReadOnlyList<GitlabProjet>> ListerProjetsAsync(CancellationToken ct = default) =>
        ListerToutAsync<GitlabProjet>("projects?membership=true", ct);

    public Task<IReadOnlyList<GitlabIssue>> ListerIssuesAsync(long projetId, CancellationToken ct = default) =>
        ListerToutAsync<GitlabIssue>($"projects/{projetId}/issues", ct);

    public async Task<GitlabGroupe> CreerGroupeAsync(string nom, string chemin, CancellationToken ct = default) =>
        await EcrireAsync<GitlabGroupe>("groups", new { name = nom, path = chemin, visibility = "private" }, ct);

    public async Task<GitlabProjet> CreerDepotAsync(long groupeId, string nom, string chemin, string description, CancellationToken ct = default) =>
        await EcrireAsync<GitlabProjet>("projects", new
        {
            name = nom,
            path = chemin,
            description,
            namespace_id = groupeId,
            visibility = "private",
            initialize_with_readme = true,
            default_branch = "main",
        }, ct);

    public async Task ProtegerBrancheAsync(long depotId, string branche, CancellationToken ct = default)
    {
        try
        {
            // push 0 = personne (tout passe par merge request), merge 30 = développeurs.
            await EcrireAsync<JsonElement>($"projects/{depotId}/protected_branches", new { name = branche, push_access_level = 0, merge_access_level = 30 }, ct);
        }
        catch (GitlabException e) when (e.CodeHttp == 409)
        {
            // déjà protégée
        }
    }

    public async Task CreerFichierAsync(long depotId, string branche, string chemin, string contenu, string messageCommit, CancellationToken ct = default) =>
        await EcrireAsync<JsonElement>($"projects/{depotId}/repository/files/{Uri.EscapeDataString(chemin)}",
            new { branch = branche, content = contenu, commit_message = messageCommit }, ct);

    public Task<IReadOnlyList<GitlabEntreeArbre>> ListerArbreAsync(long depotId, string branche, CancellationToken ct = default) =>
        ListerToutAsync<GitlabEntreeArbre>($"projects/{depotId}/repository/tree?recursive=true&ref={Uri.EscapeDataString(branche)}", ct);

    public async Task CreerBrancheAsync(long depotId, string branche, string depuis, CancellationToken ct = default) =>
        await EcrireAsync<JsonElement>($"projects/{depotId}/repository/branches", new { branch = branche, @ref = depuis }, ct);

    public async Task CommiterAsync(long depotId, string branche, string message, IReadOnlyList<GitlabActionFichier> actions, CancellationToken ct = default) =>
        await EcrireAsync<JsonElement>($"projects/{depotId}/repository/commits", new
        {
            branch = branche,
            commit_message = message,
            actions = actions.Select(a => new { action = a.Action, file_path = a.Chemin, content = a.Contenu }),
        }, ct);

    public async Task<GitlabMergeRequest> CreerMergeRequestAsync(long depotId, string source, string cible, string titre, string description, CancellationToken ct = default) =>
        await EcrireAsync<GitlabMergeRequest>($"projects/{depotId}/merge_requests",
            new { source_branch = source, target_branch = cible, title = titre, description }, ct);

    public Task<IReadOnlyList<GitlabBranche>> ListerBranchesAsync(long depotId, string prefixe, CancellationToken ct = default) =>
        ListerToutAsync<GitlabBranche>($"projects/{depotId}/repository/branches?search={Uri.EscapeDataString("^" + prefixe)}", ct);

    public async Task<IReadOnlyList<GitlabCommit>> ListerCommitsDeBrancheAsync(long depotId, string branche, string reference, CancellationToken ct = default) =>
        (await LireAsync<ComparaisonGitlab>($"projects/{depotId}/repository/compare?from={Uri.EscapeDataString(reference)}&to={Uri.EscapeDataString(branche)}", ct))?.Commits ?? [];

    public Task<IReadOnlyList<GitlabMergeRequestResume>> ListerMergeRequestsDeBrancheAsync(long depotId, string branche, CancellationToken ct = default) =>
        ListerToutAsync<GitlabMergeRequestResume>($"projects/{depotId}/merge_requests?state=all&source_branch={Uri.EscapeDataString(branche)}", ct);

    public async Task<GitlabPipeline?> DernierPipelineAsync(long depotId, string branche, CancellationToken ct = default) =>
        (await LireAsync<List<GitlabPipeline>>($"projects/{depotId}/pipelines?ref={Uri.EscapeDataString(branche)}&per_page=1", ct))?.FirstOrDefault();

    public async Task<GitlabPipeline> CreerPipelineAsync(long depotId, string reference, IReadOnlyDictionary<string, string> variables, CancellationToken ct = default) =>
        await EcrireAsync<GitlabPipeline>($"projects/{depotId}/pipeline",
            new { @ref = reference, variables = variables.Select(v => new { key = v.Key, value = v.Value }) }, ct);

    public Task<IReadOnlyList<GitlabTag>> ListerTagsAsync(long depotId, CancellationToken ct = default) =>
        ListerToutAsync<GitlabTag>($"projects/{depotId}/repository/tags", ct);

    public async Task CreerTagAsync(long depotId, string tag, string reference, CancellationToken ct = default) =>
        await EcrireAsync<JsonElement>($"projects/{depotId}/repository/tags", new { tag_name = tag, @ref = reference }, ct);

    public async Task CreerReleaseAsync(long depotId, string tag, string titre, string description, IReadOnlyList<string> milestones, CancellationToken ct = default) =>
        await EcrireAsync<JsonElement>($"projects/{depotId}/releases", new { tag_name = tag, name = titre, description, milestones }, ct);

    public Task<IReadOnlyList<GitlabMergeRequestResume>> ListerMergeRequestsDuCommitAsync(long depotId, string commit, CancellationToken ct = default) =>
        ListerToutAsync<GitlabMergeRequestResume>($"projects/{depotId}/repository/commits/{Uri.EscapeDataString(commit)}/merge_requests", ct);

    public Task<IReadOnlyList<GitlabMilestone>> ListerMilestonesAsync(long depotId, CancellationToken ct = default) =>
        ListerToutAsync<GitlabMilestone>($"projects/{depotId}/milestones", ct);

    public async Task<GitlabMilestone> CreerMilestoneAsync(long depotId, string titre, string description, CancellationToken ct = default) =>
        await EcrireAsync<GitlabMilestone>($"projects/{depotId}/milestones", new { title = titre, description }, ct);

    private sealed record ComparaisonGitlab(List<GitlabCommit> Commits);

    private async Task<T?> LireAsync<T>(string url, CancellationToken ct)
    {
        VerifierConfiguration();
        using var reponse = await EnvoyerAsync(HttpMethod.Get, url, null, ct);
        return await reponse.Content.ReadFromJsonAsync<T>(Json, ct);
    }

    private async Task<T> EcrireAsync<T>(string url, object corps, CancellationToken ct)
    {
        VerifierConfiguration();
        using var reponse = await EnvoyerAsync(HttpMethod.Post, url, corps, ct);
        return (await reponse.Content.ReadFromJsonAsync<T>(Json, ct))!;
    }

    private void VerifierConfiguration()
    {
        if (_http.BaseAddress is null || string.IsNullOrWhiteSpace(_options.Jeton))
        {
            throw new GitlabException("GitLab n'est pas configuré (Gitlab:Url / Gitlab:Jeton).");
        }
    }

    private async Task<IReadOnlyList<T>> ListerToutAsync<T>(string chemin, CancellationToken ct)
    {
        VerifierConfiguration();
        var resultat = new List<T>();
        string? page = "1";
        while (!string.IsNullOrEmpty(page))
        {
            var sep = chemin.Contains('?') ? '&' : '?';
            using var reponse = await EnvoyerAsync(HttpMethod.Get, $"{chemin}{sep}per_page=100&page={page}", null, ct);
            resultat.AddRange(await reponse.Content.ReadFromJsonAsync<List<T>>(Json, ct) ?? []);
            page = reponse.Headers.TryGetValues("X-Next-Page", out var v) ? v.FirstOrDefault() : null;
        }
        return resultat;
    }

    private async Task<HttpResponseMessage> EnvoyerAsync(HttpMethod methode, string url, object? corps, CancellationToken ct)
    {
        for (var tentative = 1; ; tentative++)
        {
            using var requete = new HttpRequestMessage(methode, url) { Content = corps is null ? null : JsonContent.Create(corps) };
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
