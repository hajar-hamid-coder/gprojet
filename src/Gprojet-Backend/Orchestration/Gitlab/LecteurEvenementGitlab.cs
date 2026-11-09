using System.Text.Json;
using Gprojet.Backend.Common;
using Gprojet.Backend.Common.Gitlab;

namespace Gprojet.Backend.Orchestration.Gitlab;

/// <summary>
/// Lit la charge utile d'un webhook GitLab (push, merge request, pipeline ; <c>object_kind</c>) sans la lier à un schéma : seuls les champs utiles
/// sont extraits, les autres types d'événement donnent un événement vide. Pipelines : seuls les états finals sont retenus.
/// </summary>
internal static class LecteurEvenementGitlab
{
    private const int MaxElements = 50;
    private const int MaxReference = 100;
    private const int MaxLibelle = 200;

    public static EvenementGitlab Lire(string corps)
    {
        try
        {
            using var document = JsonDocument.Parse(corps);
            var racine = document.RootElement;
            if (racine.ValueKind != JsonValueKind.Object)
            {
                throw new RequeteInvalideException("Charge utile GitLab invalide.");
            }

            return Texte(racine, "object_kind") switch
            {
                "push" => Push(racine),
                "merge_request" => MergeRequest(racine),
                "pipeline" => Pipeline(racine),
                _ => new EvenementGitlab(ActionGitlab.Aucune, [], []),
            };
        }
        catch (JsonException)
        {
            throw new RequeteInvalideException("Charge utile GitLab invalide.");
        }
    }

    private static EvenementGitlab Push(JsonElement racine)
    {
        var branche = (Texte(racine, "ref") ?? "").Replace("refs/heads/", "", StringComparison.Ordinal);
        var emails = new List<string?> { Texte(racine, "user_email") };
        var elements = new List<ElementGitlab>();
        if (racine.TryGetProperty("commits", out var commits) && commits.ValueKind == JsonValueKind.Array)
        {
            foreach (var commit in commits.EnumerateArray().Take(MaxElements))
            {
                var id = Texte(commit, "id") ?? "";
                var message = Texte(commit, "message") ?? "";
                emails.Add(Texte(commit, "author", "email"));
                elements.Add(new ElementGitlab(Borner(id, MaxReference), Borner($"Commit {Court(id)} : {PremiereLigne(message)}", MaxLibelle),
                    Texte(commit, "url") ?? "", $"{branche} {message}", message));
            }
        }

        return new EvenementGitlab(ActionGitlab.Aucune, Emails(emails), elements);
    }

    private static EvenementGitlab MergeRequest(JsonElement racine)
    {
        if (!racine.TryGetProperty("object_attributes", out var attributs))
        {
            return new EvenementGitlab(ActionGitlab.Aucune, [], []);
        }

        var iid = attributs.TryGetProperty("iid", out var valeur) ? valeur.ToString() : "";
        var titre = Texte(attributs, "title") ?? "";
        var description = Texte(attributs, "description") ?? "";
        var action = Texte(attributs, "action") switch
        {
            "open" or "reopen" => ActionGitlab.MergeRequestOuverte,
            "merge" => ActionGitlab.MergeRequestFusionnee,
            _ => ActionGitlab.Aucune,
        };
        var depot = Texte(racine, "project", "path_with_namespace") ?? "";
        var element = new ElementGitlab(Borner($"{depot}!{iid}", MaxReference), Borner($"Merge request !{iid} : {titre}", MaxLibelle),
            Texte(attributs, "url") ?? "", $"{Texte(attributs, "source_branch")} {titre} {description}", $"{titre}\n{description}");
        return new EvenementGitlab(action, Emails([Texte(racine, "user", "email"), Texte(attributs, "last_commit", "author", "email")]), [element]);
    }

    private static EvenementGitlab Pipeline(JsonElement racine)
    {
        string? statut = null;
        if (!racine.TryGetProperty("object_attributes", out var attributs) || (statut = Texte(attributs, "status")) is not ("success" or "failed" or "canceled"))
        {
            return new EvenementGitlab(ActionGitlab.Aucune, [], []);
        }

        var id = attributs.TryGetProperty("id", out var valeur) ? valeur.ToString() : "";
        var projet = racine.TryGetProperty("project", out var p) && p.TryGetProperty("id", out var pid) ? pid.ToString() : "";
        var adresse = Texte(racine, "project", "web_url") is { } web ? $"{web}/-/pipelines/{id}" : "";
        var message = Texte(racine, "commit", "message") ?? "";
        var element = new ElementGitlab(Borner($"pipeline:{projet}:{id}", MaxReference), Borner($"Pipeline #{id} : {statut}", MaxLibelle), adresse,
            $"{Texte(attributs, "ref")} {message}", null);
        return new EvenementGitlab(ActionGitlab.Aucune, Emails([Texte(racine, "user", "email"), Texte(racine, "commit", "author", "email")]), [element], new PipelineTermine(id, statut));
    }

    private static string[] Emails(IEnumerable<string?> emails) => [.. emails.OfType<string>().Where(e => e.Contains('@', StringComparison.Ordinal))];

    private static string? Texte(JsonElement parent, params string[] chemin)
    {
        var courant = parent;
        foreach (var nom in chemin)
        {
            if (courant.ValueKind != JsonValueKind.Object || !courant.TryGetProperty(nom, out courant))
            {
                return null;
            }
        }

        return courant.ValueKind == JsonValueKind.String ? courant.GetString() : null;
    }

    private static string Court(string sha) => sha.Length > 8 ? sha[..8] : sha;

    private static string PremiereLigne(string message) => message.Split('\n', 2)[0].Trim();

    private static string Borner(string valeur, int max) => valeur.Length > max ? valeur[..max] : valeur;
}
