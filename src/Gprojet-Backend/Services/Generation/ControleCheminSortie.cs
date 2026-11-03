using System.Collections.Frozen;

namespace Gprojet.Backend.Services.Generation;

/// <summary>
/// Contrôle anti-traversée d'un chemin de sortie rendu : relatif, séparateur <c>/</c> seul, sans segment vide, <c>.</c> ou <c>..</c>, sans lecteur
/// (<c>C:</c>), <c>~</c> initial, caractère de contrôle ou interdit sous Windows (<c>&lt;&gt;:"|?*\</c>), sans segment terminé par un point ou une
/// espace ni nom réservé Windows (CON, NUL, COM1…), 260 caractères au plus. Le chemin accepté reste confiné sous la racine de sortie.
/// </summary>
internal static class ControleCheminSortie
{
    public const int LongueurMax = 260;

    private static readonly FrozenSet<string> Reserves = new[] { "CON", "PRN", "AUX", "NUL" }
        .Concat(Enumerable.Range(1, 9).SelectMany(i => new[] { $"COM{i}", $"LPT{i}" }))
        .ToFrozenSet(StringComparer.OrdinalIgnoreCase);

    /// <summary>Motif de refus, ou null si le chemin est acceptable.</summary>
    public static string? Refus(string chemin)
    {
        if (string.IsNullOrWhiteSpace(chemin))
        {
            return "chemin de sortie vide";
        }

        if (chemin.Length > LongueurMax)
        {
            return $"chemin de sortie de plus de {LongueurMax} caractères";
        }

        if (chemin.Any(c => char.IsControl(c) || c is '<' or '>' or ':' or '"' or '|' or '?' or '*' or '\\'))
        {
            return "caractère interdit dans le chemin de sortie (contrôle, \\, : ou <>\"|?*)";
        }

        if (chemin[0] is '/' or '~')
        {
            return "chemin de sortie absolu interdit";
        }

        foreach (var segment in chemin.Split('/'))
        {
            if (segment.Length == 0 || segment is "." or "..")
            {
                return $"segment « {segment} » interdit dans le chemin de sortie (traversée)";
            }

            if (segment[^1] is '.' or ' ' || segment[0] == ' ')
            {
                return $"segment « {segment} » commençant par une espace ou finissant par un point ou une espace";
            }

            if (Reserves.Contains(segment.Split('.')[0]))
            {
                return $"nom réservé « {segment} » dans le chemin de sortie";
            }
        }

        return null;
    }
}
