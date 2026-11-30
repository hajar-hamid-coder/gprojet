using System.Net.Http.Json;
using System.Text.Json;

namespace Gprojet.E2E.Tests;

/// <summary>
/// Client API de préparation de données (authentification de développement, en-tête X-Dev-Matricule). Réservé à l'amont d'une étape :
/// l'étape testée, elle, passe toujours par l'interface.
/// </summary>
internal sealed class ApiDev(string url, string matricule) : IDisposable
{
    private readonly HttpClient _http = Creer(url, matricule);

    private static HttpClient Creer(string url, string matricule)
    {
        var http = new HttpClient { BaseAddress = new Uri(url) };
        http.DefaultRequestHeaders.Add("X-Dev-Matricule", matricule);
        return http;
    }

    public void Dispose() => _http.Dispose();

    public async Task<JsonElement> GetAsync(string chemin) => await LireAsync(await _http.GetAsync(chemin), "GET " + chemin);

    public async Task<JsonElement> PostAsync(string chemin, object? corps = null) =>
        await LireAsync(await _http.PostAsJsonAsync(chemin, corps ?? new { }), "POST " + chemin);

    public async Task<int> StatutGetAsync(string chemin) => (int)(await _http.GetAsync(chemin)).StatusCode;

    private static async Task<JsonElement> LireAsync(HttpResponseMessage rep, string appel)
    {
        var texte = await rep.Content.ReadAsStringAsync();
        if (!rep.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"Préparation E2E : {appel} a répondu {(int)rep.StatusCode} : {texte}");
        }

        return string.IsNullOrWhiteSpace(texte) ? default : JsonDocument.Parse(texte).RootElement.Clone();
    }
}

/// <summary>Données de préparation : identifiants de référence de la base de démonstration et projets menés jusqu'à un état donné.</summary>
internal static class Preparation
{
    public static string Suffixe() => Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();

    public static async Task<Guid> EntiteIdAsync(ApiDev api, string code) =>
        (await api.GetAsync("/api/organisation/entites")).EnumerateArray().First(e => e.GetProperty("code").GetString() == code).GetProperty("id").GetGuid();

    public static async Task<string> LibelleEntiteAsync(ApiDev api, string code) =>
        (await api.GetAsync("/api/organisation/entites")).EnumerateArray().First(e => e.GetProperty("code").GetString() == code).GetProperty("libelle").GetString()!;

    public static async Task<Guid> AgentIdAsync(ApiDev api, string matricule) =>
        (await api.GetAsync($"/api/organisation/agents?matricule={matricule}")).GetProperty("elements").EnumerateArray()
            .First(a => a.GetProperty("matricule").GetString() == matricule).GetProperty("id").GetGuid();

    public static async Task<Guid> CreerProjetAsync(ApiDev api, string intitule)
    {
        var types = await api.GetAsync("/api/projets/types-projet");
        var typeId = types.EnumerateArray().First(t => t.GetProperty("actif").GetBoolean()).GetProperty("id").GetGuid();
        return (await api.PostAsync("/api/projets", new { intitule, typeProjetId = typeId })).GetProperty("id").GetGuid();
    }

    /// <summary>Affecte le projet à une entité cible, puis le chef cible accepte (API) : un cran de la cascade.</summary>
    public static async Task AffecterEtAccepterAsync(string url, Guid projetId, string matriculeSource, string matriculeCible, string codeCible, bool dejaAffecte = false)
    {
        using var source = new ApiDev(url, matriculeSource);
        var cible = await EntiteIdAsync(source, codeCible);
        var aff = dejaAffecte
            ? (await source.GetAsync($"/api/projets/{projetId}/affectations")).EnumerateArray().Last(a => a.GetProperty("entiteCibleId").GetGuid() == cible)
            : await source.PostAsync($"/api/projets/{projetId}/affectations", new { entiteCibleId = cible });
        using var chef = new ApiDev(url, matriculeCible);
        await chef.PostAsync($"/api/projets/{projetId}/affectations/{aff.GetProperty("id").GetGuid()}/acceptation");
    }

    /// <summary>Projet EN_COURS dans SRV-APP-WEB : créé par le directeur A0001, affecté DIV-APP (A0002) puis SRV-APP-WEB (A0008).</summary>
    public static async Task<Guid> ProjetEnCoursAsync(string url, string intitule)
    {
        using var directeur = new ApiDev(url, "A0001");
        var id = await CreerProjetAsync(directeur, intitule);
        await AffecterEtAccepterAsync(url, id, "A0001", "A0002", "DIV-APP");
        await AffecterEtAccepterAsync(url, id, "A0002", "A0008", "SRV-APP-WEB");
        return id;
    }

    /// <summary>Le chef du service porteur ajoute l'agent à l'équipe (composition d'équipe testée par l'interface dans un autre parcours).</summary>
    public static async Task AjouterMembreAsync(string url, Guid projetId, string matricule)
    {
        using var chef = new ApiDev(url, "A0008");
        await chef.PostAsync($"/api/projets/{projetId}/membres", new { agentId = await AgentIdAsync(chef, matricule) });
    }

    /// <summary>Tâche (dans la première phase du modèle) et ticket assigné à l'agent : aucune interface ne les crée aujourd'hui.</summary>
    public static async Task<string> TacheEtTicketAsync(HoteE2E hote, Guid projetId, string suffixe, string matriculeAssigne)
    {
        await AjouterMembreAsync(hote.Url, projetId, matriculeAssigne); // un ticket ne s'assigne qu'à un membre de l'équipe
        using var chef = new ApiDev(hote.Url, "A0008");
        var phases = await chef.GetAsync($"/api/projets/{projetId}/phases");
        var phaseId = phases.EnumerateArray().First().GetProperty("id").GetGuid();
        var tache = await chef.PostAsync($"/api/projets/{projetId}/taches", new { titre = "Tâche E2E " + suffixe, phaseId, chargeEstimeeH = 8 });
        var assigne = await AgentIdAsync(chef, matriculeAssigne);
        var titre = "Ticket E2E " + suffixe;
        var ticket = await chef.PostAsync($"/api/projets/{projetId}/tickets",
            new { titre, tacheId = tache.GetProperty("id").GetGuid(), typeTicketId = hote.TypeTicketId("STORY"), assigneId = assigne, estimationH = 4 });
        return ticket.GetProperty("numero").GetString()!;
    }
}
