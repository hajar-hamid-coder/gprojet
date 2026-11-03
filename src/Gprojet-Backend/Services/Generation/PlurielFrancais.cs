using System.Collections.Frozen;

namespace Gprojet.Backend.Services.Generation;

/// <summary>
/// Pluriel français du dernier mot d'un texte (<c>pluriel</c> des templates : <c>type_projet</c> → <c>type_projets</c>, <c>TypeProjet</c> → <c>TypeProjets</c>),
/// casse du mot conservée (minuscules, Initiale, MAJUSCULES). Règles : table d'exceptions d'abord ; mot en -s, -x, -z invariable ; -au, -eau, -eu → +x ;
/// -al → -aux ; sinon +s (donc -ail → -ails et -ou → -ous hors exceptions). Pour étendre : ajouter une entrée à <see cref="Exceptions"/> (et un cas
/// au test) ; le pluriel saisi d'une entité (<c>entite.nom_pluriel</c>) reste la référence pour les libellés.
/// </summary>
internal static class PlurielFrancais
{
    public static readonly FrozenDictionary<string, string> Exceptions = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        // -ail → -aux
        ["bail"] = "baux", ["corail"] = "coraux", ["émail"] = "émaux", ["soupirail"] = "soupiraux",
        ["travail"] = "travaux", ["vantail"] = "vantaux", ["vitrail"] = "vitraux",
        // -ou → -oux
        ["bijou"] = "bijoux", ["caillou"] = "cailloux", ["chou"] = "choux", ["genou"] = "genoux", ["hibou"] = "hiboux",
        ["joujou"] = "joujoux", ["pou"] = "poux",
        // -al → -als
        ["bal"] = "bals", ["cal"] = "cals", ["carnaval"] = "carnavals", ["chacal"] = "chacals", ["festival"] = "festivals",
        ["récital"] = "récitals", ["recital"] = "recitals", ["régal"] = "régals", ["regal"] = "regals",
        // -au / -eu → +s
        ["landau"] = "landaus", ["sarrau"] = "sarraus", ["bleu"] = "bleus", ["pneu"] = "pneus", ["émeu"] = "émeus", ["emeu"] = "emeus",
        // irréguliers
        ["œil"] = "yeux", ["oeil"] = "yeux", ["ciel"] = "cieux",
    }.ToFrozenDictionary(StringComparer.Ordinal);

    public static string Pluriel(string? texte)
    {
        if (string.IsNullOrEmpty(texte))
        {
            return "";
        }

        // Dernier mot : dernière suite de lettres, coupée avant une majuscule précédée d'une minuscule (PascalCase).
        var fin = texte.Length;
        while (fin > 0 && !char.IsLetter(texte[fin - 1]))
        {
            fin--;
        }

        if (fin == 0)
        {
            return texte;
        }

        var debut = fin - 1;
        while (debut > 0 && char.IsLetter(texte[debut - 1]) && !(char.IsUpper(texte[debut]) && char.IsLower(texte[debut - 1])))
        {
            debut--;
        }

        return string.Concat(texte.AsSpan(0, debut), PlurielMot(texte[debut..fin]), texte.AsSpan(fin));
    }

    private static string PlurielMot(string mot)
    {
        var bas = mot.ToLowerInvariant();
        var pluriel = Exceptions.TryGetValue(bas, out var exception) ? exception
            : bas.EndsWith('s') || bas.EndsWith('x') || bas.EndsWith('z') ? bas
            : bas.EndsWith("au", StringComparison.Ordinal) || bas.EndsWith("eu", StringComparison.Ordinal) ? bas + "x"
            : bas.EndsWith("al", StringComparison.Ordinal) ? bas[..^2] + "aux"
            : bas + "s";
        return mot.All(c => !char.IsLower(c)) && mot.Length > 1 ? pluriel.ToUpperInvariant()
            : char.IsUpper(mot[0]) ? char.ToUpperInvariant(pluriel[0]) + pluriel[1..]
            : pluriel;
    }
}
