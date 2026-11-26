using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Securite;

namespace Gprojet.Backend.Services.Securite;

/// <summary>Lecture d'un rapport GitLab (gl-sast / dast / dependency-scanning / container-scanning-report.json, schéma commun : vulnerabilities[]).</summary>
public static partial class RapportGitlabSecurite
{
    public const int ConstatsMax = 5000;

    public static IReadOnlyList<ConstatSecurite> Lire(string json, SourceVulnerabilite source)
    {
        try
        {
            using var doc = JsonDocument.Parse(json, new JsonDocumentOptions { MaxDepth = 32 });
            if (doc.RootElement.ValueKind != JsonValueKind.Object || !doc.RootElement.TryGetProperty("vulnerabilities", out var liste) || liste.ValueKind != JsonValueKind.Array)
            {
                throw new RequeteInvalideException("Le rapport ne contient pas de tableau « vulnerabilities ».");
            }

            if (liste.GetArrayLength() > ConstatsMax)
            {
                throw new RequeteInvalideException($"Le rapport dépasse {ConstatsMax} constats.");
            }

            var outilRapport = Texte(doc.RootElement, "scanner", "name");
            return [.. liste.EnumerateArray().Where(v => v.ValueKind == JsonValueKind.Object).Select(v => Convertir(v, source, outilRapport))];
        }
        catch (JsonException)
        {
            throw new RequeteInvalideException("Le rapport n'est pas un JSON valide.");
        }
    }

    private static ConstatSecurite Convertir(JsonElement v, SourceVulnerabilite source, string? outilRapport)
    {
        var nom = Texte(v, "name") ?? Texte(v, "message") ?? "Vulnérabilité sans titre";
        string? cve = null, cwe = null;
        if (v.TryGetProperty("identifiers", out var ids) && ids.ValueKind == JsonValueKind.Array)
        {
            foreach (var i in ids.EnumerateArray().Where(i => i.ValueKind == JsonValueKind.Object))
            {
                var valeur = Texte(i, "value");
                switch (Texte(i, "type")?.ToLowerInvariant())
                {
                    case "cve" when valeur is not null && CveRegex().IsMatch(valeur):
                        cve ??= valeur;
                        break;
                    case "cwe" when valeur is not null:
                        var n = valeur.StartsWith("CWE-", StringComparison.OrdinalIgnoreCase) ? valeur[4..] : valeur;
                        cwe ??= n.Length is > 0 and <= 10 && n.All(char.IsAsciiDigit) ? $"CWE-{n}" : null;
                        break;
                }
            }
        }

        var (actif, emplacement) = Localiser(v);
        var vecteur = v.TryGetProperty("cvss_vectors", out var cv) && cv.ValueKind == JsonValueKind.Array
            ? cv.EnumerateArray().Select(e => Texte(e, "vector")).FirstOrDefault(s => s is not null && Valide(s))
            : null;
        var empreinte = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"{source}|{cve ?? nom}|{emplacement}"))).ToLowerInvariant();
        return new ConstatSecurite(
            Couper(nom, 200)!, Couper(Texte(v, "description"), 4000), Criticite(Texte(v, "severity")), cve, cwe,
            Couper(actif, 250), Couper(emplacement, 500), Couper(Texte(v, "scanner", "name") ?? outilRapport, 100), vecteur, empreinte);
    }

    private static bool Valide(string vecteur)
    {
        try
        {
            _ = CalculCvss.Score(vecteur);
            return true;
        }
        catch (RequeteInvalideException)
        {
            return false;
        }
    }

    /// <summary>(actif, emplacement) : dépendance = paquet@version dans le fichier ; conteneur = image ; DAST = hôte + chemin ; SAST = fichier:ligne.</summary>
    private static (string? Actif, string? Emplacement) Localiser(JsonElement v)
    {
        if (!v.TryGetProperty("location", out var l) || l.ValueKind != JsonValueKind.Object)
        {
            return (null, null);
        }

        var fichier = Texte(l, "file");
        var ligne = l.TryGetProperty("start_line", out var s) && s.ValueKind == JsonValueKind.Number ? $":{s.GetRawText()}" : string.Empty;
        var paquet = Texte(l, "dependency", "package", "name");
        var image = Texte(l, "image");
        var hote = Texte(l, "hostname");
        if (paquet is not null)
        {
            var version = Texte(l, "dependency", "version");
            return (paquet, $"{paquet}@{version}{(fichier is null ? string.Empty : $" ({fichier})")}");
        }

        if (image is not null)
        {
            var os = Texte(l, "operating_system");
            return (image, $"{image}{(os is null ? string.Empty : $" ({os})")}");
        }

        return hote is not null ? (hote, $"{hote}{Texte(l, "path")}") : (fichier, fichier is null ? null : $"{fichier}{ligne}");
    }

    private static CriticiteVulnerabilite Criticite(string? severite) => severite?.ToLowerInvariant() switch
    {
        "critical" => CriticiteVulnerabilite.Critique,
        "high" => CriticiteVulnerabilite.Elevee,
        "medium" => CriticiteVulnerabilite.Moyenne,
        "low" => CriticiteVulnerabilite.Faible,
        "info" or "unknown" => CriticiteVulnerabilite.Aucune,
        _ => CriticiteVulnerabilite.Moyenne,
    };

    private static string? Texte(JsonElement e, params string[] chemin)
    {
        foreach (var cle in chemin)
        {
            if (e.ValueKind != JsonValueKind.Object || !e.TryGetProperty(cle, out e))
            {
                return null;
            }
        }

        return e.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(e.GetString()) ? e.GetString()!.Trim() : null;
    }

    private static string? Couper(string? s, int max) => s is { Length: var n } && n > max ? s[..max] : s;

    [GeneratedRegex("^CVE-[0-9]{4}-[0-9]{4,}$")]
    private static partial Regex CveRegex();
}
