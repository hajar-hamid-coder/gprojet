using System.Text.RegularExpressions;

namespace Gprojet.Backend.Common.Gitlab;

/// <summary>Numéros de ticket (<c>PRJ-2026-0042-T153</c>) cités dans un texte GitLab : insensible à la casse, rendus en majuscules, sans doublon.</summary>
public static partial class NumerosTicket
{
    [GeneratedRegex(@"(?<![A-Za-z0-9])[A-Za-z][A-Za-z0-9]*-\d{4}-\d{4}-T\d+(?![0-9])", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Motif();

    public static IReadOnlyList<string> Extraire(string texte) =>
        [.. Motif().Matches(texte).Select(m => m.Value.ToUpperInvariant()).Distinct()];
}
