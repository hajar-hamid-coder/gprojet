using System.Text.RegularExpressions;

namespace Gprojet.Backend.Common.Gitlab;

/// <summary>Marque <c>[gitlab:&lt;référence&gt;]</c> déposée en commentaire d'un ticket par le webhook ; une merge request a la référence <c>chemin!iid</c>.</summary>
public static partial class MarqueGitlab
{
    public const string Prefixe = "[gitlab:";

    [GeneratedRegex(@"\[gitlab:([^\]\s!]+![0-9]+)\]", RegexOptions.CultureInvariant)]
    private static partial Regex MotifMergeRequest();

    public static string Formater(string reference) => $"{Prefixe}{reference}]";

    /// <summary>Références des merge requests marquées dans <paramref name="texte"/>, sans doublon, dans l'ordre d'apparition.</summary>
    public static IReadOnlyList<string> MergeRequests(string texte) =>
        [.. MotifMergeRequest().Matches(texte).Select(m => m.Groups[1].Value).Distinct(StringComparer.Ordinal)];
}
