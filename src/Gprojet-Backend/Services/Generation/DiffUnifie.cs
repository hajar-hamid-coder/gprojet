using System.Globalization;
using System.Text;

namespace Gprojet.Backend.Services.Generation;

/// <summary>
/// Diff unifié textuel déterministe (format <c>diff -u</c> : en-têtes <c>--- a/</c> / <c>+++ b/</c> ou <c>/dev/null</c>, blocs <c>@@ -l,n +l,n @@</c>,
/// 3 lignes de contexte, « ,1 » omis, ligne de départ précédente pour un côté vide). Lignes séparées par <c>\n</c> (un <c>\r</c> reste dans la ligne).
/// Les préfixe et suffixe communs sont écartés avant une plus longue sous-suite commune ; au-delà de <see cref="CellulesMax"/> la partie centrale
/// est rendue en suppression puis ajout (diff exact mais non minimal). Sortie bornée à <c>tailleMax</c> caractères.
/// </summary>
public static class DiffUnifie
{
    public const int TailleMaxDefaut = 64 * 1024;
    public const string MarqueTronque = "\\ diff tronqué\n";
    private const int Contexte = 3;
    private const long CellulesMax = 2_000_000;

    public static string Calculer(string chemin, string? avant, string? apres, int tailleMax = TailleMaxDefaut)
    {
        var a = Lignes(avant);
        var b = Lignes(apres);
        var ops = Operations(a, b);
        var sortie = new StringBuilder()
            .Append(avant is null ? "--- /dev/null\n" : $"--- a/{chemin}\n")
            .Append(apres is null ? "+++ /dev/null\n" : $"+++ b/{chemin}\n");

        // Positions (lignes déjà consommées de a et de b) avant chaque opération.
        var posA = new int[ops.Count + 1];
        var posB = new int[ops.Count + 1];
        for (var i = 0; i < ops.Count; i++)
        {
            posA[i + 1] = posA[i] + (ops[i].Signe == '+' ? 0 : 1);
            posB[i + 1] = posB[i] + (ops[i].Signe == '-' ? 0 : 1);
        }

        var k = 0;
        while (k < ops.Count)
        {
            if (ops[k].Signe == ' ')
            {
                k++;
                continue;
            }

            var debut = Math.Max(0, k - Contexte);
            var dernier = k;
            for (var j = k + 1; j < ops.Count; j++)
            {
                if (ops[j].Signe != ' ')
                {
                    dernier = j;
                }
                else if (j - dernier > 2 * Contexte)
                {
                    break;
                }
            }

            var fin = Math.Min(ops.Count, dernier + 1 + Contexte);
            sortie.Append("@@ -").Append(Plage(posA[debut], posA[fin] - posA[debut]))
                .Append(" +").Append(Plage(posB[debut], posB[fin] - posB[debut])).Append(" @@\n");
            for (var i = debut; i < fin; i++)
            {
                sortie.Append(ops[i].Signe).Append(ops[i].Ligne).Append('\n');
                if (sortie.Length > tailleMax)
                {
                    return Tronquer(sortie, tailleMax);
                }
            }

            k = fin;
        }

        return sortie.ToString();
    }

    private static string Tronquer(StringBuilder sortie, int tailleMax)
    {
        var texte = sortie.ToString(0, Math.Min(sortie.Length, tailleMax));
        return string.Concat(texte.AsSpan(0, texte.LastIndexOf('\n') + 1), MarqueTronque);
    }

    /// <summary>« début,nombre » ; un côté vide part de la ligne précédente, « ,1 » est omis.</summary>
    private static string Plage(int avantDebut, int nombre) => nombre switch
    {
        0 => $"{avantDebut.ToString(CultureInfo.InvariantCulture)},0",
        1 => (avantDebut + 1).ToString(CultureInfo.InvariantCulture),
        _ => $"{(avantDebut + 1).ToString(CultureInfo.InvariantCulture)},{nombre.ToString(CultureInfo.InvariantCulture)}",
    };

    private static string[] Lignes(string? texte)
    {
        if (string.IsNullOrEmpty(texte))
        {
            return [];
        }

        var lignes = texte.Split('\n');
        return texte.EndsWith('\n') ? lignes[..^1] : lignes;
    }

    private static List<(char Signe, string Ligne)> Operations(string[] a, string[] b)
    {
        var prefixe = 0;
        while (prefixe < a.Length && prefixe < b.Length && a[prefixe] == b[prefixe])
        {
            prefixe++;
        }

        var suffixe = 0;
        while (suffixe < a.Length - prefixe && suffixe < b.Length - prefixe && a[^(suffixe + 1)] == b[^(suffixe + 1)])
        {
            suffixe++;
        }

        var ops = new List<(char, string)>(a.Length + b.Length);
        ops.AddRange(a[..prefixe].Select(l => (' ', l)));
        var x = a[prefixe..(a.Length - suffixe)];
        var y = b[prefixe..(b.Length - suffixe)];
        if ((long)(x.Length + 1) * (y.Length + 1) > CellulesMax)
        {
            ops.AddRange(x.Select(l => ('-', l)));
            ops.AddRange(y.Select(l => ('+', l)));
        }
        else
        {
            // l[i, j] = longueur de la plus longue sous-suite commune de x[i..] et y[j..].
            var largeur = y.Length + 1;
            var l = new int[(x.Length + 1) * largeur];
            for (var i = x.Length - 1; i >= 0; i--)
            {
                for (var j = y.Length - 1; j >= 0; j--)
                {
                    l[(i * largeur) + j] = x[i] == y[j] ? l[((i + 1) * largeur) + j + 1] + 1 : Math.Max(l[((i + 1) * largeur) + j], l[(i * largeur) + j + 1]);
                }
            }

            int p = 0, q = 0;
            while (p < x.Length || q < y.Length)
            {
                if (p < x.Length && q < y.Length && x[p] == y[q])
                {
                    ops.Add((' ', x[p++]));
                    q++;
                }
                else if (q == y.Length || (p < x.Length && l[((p + 1) * largeur) + q] >= l[(p * largeur) + q + 1]))
                {
                    ops.Add(('-', x[p++]));
                }
                else
                {
                    ops.Add(('+', y[q++]));
                }
            }
        }

        ops.AddRange(a[(a.Length - suffixe)..].Select(l => (' ', l)));
        return ops;
    }
}
