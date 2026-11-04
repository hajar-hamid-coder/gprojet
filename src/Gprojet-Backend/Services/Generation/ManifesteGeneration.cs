using System.Text;
using System.Text.Json;
using Gprojet.Backend.Common;

namespace Gprojet.Backend.Services.Generation;

/// <summary>
/// Manifeste d'un dossier cible (<c>.generation/manifeste.json</c>, versionnable) : empreinte SHA-256 de chaque fichier régénéré tel que le générateur
/// l'a écrit. Les fichiers générés une seule fois n'y figurent pas (ils appartiennent au développeur dès leur création). Sortie déterministe :
/// chemins triés en ordinal, aucune date.
/// </summary>
public static class ManifesteGeneration
{
    private const int Version = 1;

    public static string Ecrire(IEnumerable<KeyValuePair<string, string>> fichiers)
    {
        using var flux = new MemoryStream();
        using (var w = new Utf8JsonWriter(flux, new JsonWriterOptions { Indented = true, NewLine = "\n" }))
        {
            w.WriteStartObject();
            w.WriteNumber("version", Version);
            w.WriteStartObject("fichiers");
            foreach (var (chemin, empreinte) in fichiers.OrderBy(f => f.Key, StringComparer.Ordinal))
            {
                w.WriteString(chemin, empreinte);
            }

            w.WriteEndObject();
            w.WriteEndObject();
        }

        return Encoding.UTF8.GetString(flux.ToArray()) + "\n";
    }

    /// <summary>Manifeste vide si absent ; <see cref="RegleMetierException"/> s'il est illisible (jamais deviné : il protège le code manuel).</summary>
    public static IReadOnlyDictionary<string, string> Lire(string? json)
    {
        var fichiers = new Dictionary<string, string>(StringComparer.Ordinal);
        if (json is null)
        {
            return fichiers;
        }

        try
        {
            using var doc = JsonDocument.Parse(json);
            if (!doc.RootElement.TryGetProperty("version", out var v) || v.GetInt32() != Version
                || !doc.RootElement.TryGetProperty("fichiers", out var liste) || liste.ValueKind != JsonValueKind.Object)
            {
                throw Illisible("version ou liste des fichiers absente");
            }

            foreach (var p in liste.EnumerateObject())
            {
                var empreinte = p.Value.ValueKind == JsonValueKind.String ? p.Value.GetString()! : "";
                if (ControleCheminSortie.Refus(p.Name) is not null || PlanRegeneration.MotifReserve(p.Name) is not null
                    || empreinte.Length != 64 || !empreinte.All(char.IsAsciiHexDigitLower) || !fichiers.TryAdd(p.Name, empreinte))
                {
                    throw Illisible($"entrée invalide « {p.Name} »");
                }
            }
        }
        catch (Exception e) when (e is JsonException or InvalidOperationException or FormatException)
        {
            throw Illisible("JSON invalide");
        }

        return fichiers;
    }

    private static RegleMetierException Illisible(string motif) =>
        new($"Manifeste de génération (.generation/manifeste.json) illisible : {motif}. Restaurez-le depuis le dépôt avant de régénérer.");
}
