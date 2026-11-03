using System.Text.Json.Nodes;
using Gprojet.Backend.Contracts.Modelisation;

namespace Gprojet.Backend.Orchestration.Modelisation;

/// <summary>
/// Comparaison pure de deux versions d'un modèle, sans base : chaque version est un document JSON sans identifiant (format d'échange + « diagrammes »),
/// dont les éléments se retrouvent par clé logique (code de module, nom technique, nom d'index…). Résultat déterministe : trié par chemin, type, champ.
/// Un élément ajouté ou supprimé donne une seule ligne (ses descendants suivent) ; un élément présent des deux côtés donne une ligne par champ modifié.
/// </summary>
public static class ComparateurModeles
{
    private sealed record Enfant(string Propriete, TypeElementComparaisonDto Type, Func<JsonObject, string> Cle);

    private static readonly Dictionary<TypeElementComparaisonDto, Enfant[]> Schema = new()
    {
        [TypeElementComparaisonDto.Modele] =
        [
            new("modules", TypeElementComparaisonDto.Module, o => Texte(o, "code")),
            new("associations", TypeElementComparaisonDto.Association, o => Texte(o, "nomTechnique")),
            new("diagrammes", TypeElementComparaisonDto.Diagramme, o => $"{Texte(o, "type")}:{Texte(o, "nom")}"),
        ],
        [TypeElementComparaisonDto.Module] =
        [
            new("enumerations", TypeElementComparaisonDto.Enumeration, o => Texte(o, "nomTechnique")),
            new("entites", TypeElementComparaisonDto.Entite, o => Texte(o, "nomTechnique")),
        ],
        [TypeElementComparaisonDto.Enumeration] = [new("valeurs", TypeElementComparaisonDto.ValeurEnumeration, o => Texte(o, "code"))],
        [TypeElementComparaisonDto.Entite] =
        [
            new("attributs", TypeElementComparaisonDto.Attribut, o => Texte(o, "nomTechnique")),
            new("index", TypeElementComparaisonDto.Index, o => Texte(o, "nom")),
            new("methodes", TypeElementComparaisonDto.Methode, o => Texte(o, "nom")),
        ],
        [TypeElementComparaisonDto.Index] = [new("attributs", TypeElementComparaisonDto.AttributIndex, o => Texte(o, "attribut"))],
        [TypeElementComparaisonDto.Methode] = [new("parametres", TypeElementComparaisonDto.ParametreMethode, o => Texte(o, "nom"))],
        [TypeElementComparaisonDto.Association] =
        [
            new("pattes", TypeElementComparaisonDto.Patte, o => $"{Texte(o["entite"]?.AsObject(), "module")}.{Texte(o["entite"]?.AsObject(), "nomTechnique")}#{Texte(o, "role")}"),
            new("attributs", TypeElementComparaisonDto.Attribut, o => Texte(o, "nomTechnique")),
        ],
        [TypeElementComparaisonDto.Diagramme] = [new("elements", TypeElementComparaisonDto.ElementDiagramme, o => $"{Texte(o, "typeElement")}:{Texte(o, "ref")}")],
    };

    public static IReadOnlyList<ChangementModeleDto> Comparer(JsonObject de, JsonObject vers)
    {
        ArgumentNullException.ThrowIfNull(de);
        ArgumentNullException.ThrowIfNull(vers);
        var sortie = new List<ChangementModeleDto>();
        Comparer(TypeElementComparaisonDto.Modele, "", de, vers, sortie);
        return [.. sortie.OrderBy(c => c.Chemin, StringComparer.Ordinal).ThenBy(c => c.TypeElement).ThenBy(c => c.Champ, StringComparer.Ordinal).ThenBy(c => c.Nature)];
    }

    private static void Comparer(TypeElementComparaisonDto type, string chemin, JsonObject a, JsonObject b, List<ChangementModeleDto> sortie)
    {
        var enfants = Schema.GetValueOrDefault(type) ?? [];
        var collections = enfants.Select(e => e.Propriete).ToHashSet(StringComparer.Ordinal);
        foreach (var champ in a.Select(p => p.Key).Union(b.Select(p => p.Key)).Where(k => !collections.Contains(k)).Order(StringComparer.Ordinal))
        {
            var avant = Valeur(a[champ]);
            var apres = Valeur(b[champ]);
            if (avant != apres)
            {
                sortie.Add(new(NatureChangementDto.Modification, type, chemin, champ, avant, apres));
            }
        }

        foreach (var enfant in enfants)
        {
            var ea = Indexer(a, enfant);
            var eb = Indexer(b, enfant);
            foreach (var cle in ea.Keys.Union(eb.Keys))
            {
                var sous = chemin.Length == 0 ? cle : $"{chemin}/{cle}";
                if (!eb.TryGetValue(cle, out var apres))
                {
                    sortie.Add(new(NatureChangementDto.Suppression, enfant.Type, sous));
                }
                else if (!ea.TryGetValue(cle, out var avant))
                {
                    sortie.Add(new(NatureChangementDto.Ajout, enfant.Type, sous));
                }
                else
                {
                    Comparer(enfant.Type, sous, avant, apres, sortie);
                }
            }
        }
    }

    /// <summary>Éléments d'une collection par clé ; une clé en double est suffixée (#2, #3…) dans l'ordre du document.</summary>
    private static Dictionary<string, JsonObject> Indexer(JsonObject parent, Enfant enfant)
    {
        var resultat = new Dictionary<string, JsonObject>(StringComparer.Ordinal);
        foreach (var element in (parent[enfant.Propriete] as JsonArray ?? []).OfType<JsonObject>())
        {
            var cle = enfant.Cle(element);
            for (var n = 2; resultat.ContainsKey(cle); n++)
            {
                cle = $"{enfant.Cle(element)}~{n}";
            }

            resultat[cle] = element;
        }

        return resultat;
    }

    private static string Texte(JsonObject? objet, string propriete) => objet?[propriete]?.ToString() ?? "";

    private static string? Valeur(JsonNode? noeud) =>
        noeud is null ? null : noeud is JsonValue v && v.TryGetValue<string>(out var s) ? s : noeud.ToJsonString();
}
