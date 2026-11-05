namespace Gprojet.Backend.Infrastructure.Gitlab;

/// <summary>Section « Gitlab » (H-011) : URL et jeton viennent de la configuration sécurisée (variables d'environnement / secrets), jamais du dépôt.</summary>
public sealed class GitlabOptions
{
    public string Url { get; set; } = "";

    public string Jeton { get; set; } = "";

    /// <summary>Jeton secret attendu dans l'en-tête X-Gitlab-Token des webhooks entrants ; vide = webhooks refusés (401).</summary>
    public string SecretWebhook { get; set; } = "";

    public int TentativesMax { get; set; } = 3;

    /// <summary>Attente avant nouvelle tentative quand GitLab n'envoie pas d'en-tête Retry-After.</summary>
    public TimeSpan DelaiParDefaut { get; set; } = TimeSpan.FromSeconds(1);
}
