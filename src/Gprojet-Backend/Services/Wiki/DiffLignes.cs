using Gprojet.Backend.Common;

namespace Gprojet.Backend.Services.Wiki;

/// <summary>Sort d'une ligne entre deux textes.</summary>
public enum SortLigne
{
    Identique,
    Ajoutee,
    Supprimee,
}

public sealed record LigneDiff(SortLigne Type, string Texte);

/// <summary>Différence ligne à ligne de deux textes (plus longue sous-suite commune, O(n·m) : suffisant pour des pages bornées à <c>LimitesWiki.ContenuMax</c>).</summary>
public static class DiffLignes
{
    public static IReadOnlyList<LigneDiff> Comparer(string avant, string apres)
    {
        string[] a = avant.Split('\n'), b = apres.Split('\n');
        if ((long)a.Length * b.Length > 4_000_000)
        {
            throw new RegleMetierException("Pages trop longues pour être comparées ligne à ligne.");
        }

        var lcs = new int[a.Length + 1, b.Length + 1];
        for (var i = a.Length - 1; i >= 0; i--)
        {
            for (var j = b.Length - 1; j >= 0; j--)
            {
                lcs[i, j] = a[i] == b[j] ? lcs[i + 1, j + 1] + 1 : Math.Max(lcs[i + 1, j], lcs[i, j + 1]);
            }
        }

        List<LigneDiff> lignes = [];
        int x = 0, y = 0;
        while (x < a.Length && y < b.Length)
        {
            if (a[x] == b[y])
            {
                lignes.Add(new(SortLigne.Identique, a[x++]));
                y++;
            }
            else if (lcs[x + 1, y] >= lcs[x, y + 1])
            {
                lignes.Add(new(SortLigne.Supprimee, a[x++]));
            }
            else
            {
                lignes.Add(new(SortLigne.Ajoutee, b[y++]));
            }
        }

        lignes.AddRange(a.Skip(x).Select(l => new LigneDiff(SortLigne.Supprimee, l)));
        lignes.AddRange(b.Skip(y).Select(l => new LigneDiff(SortLigne.Ajoutee, l)));
        return lignes;
    }
}
