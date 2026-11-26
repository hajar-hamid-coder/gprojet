using System.Text.RegularExpressions;

namespace Gprojet.Backend.Services.Wiki;

/// <summary>Extraction des liens <c>[[ticket:NUMERO]]</c> d'un Markdown (seul type d'élément géré : shortcut, ajouter un type = une alternative de l'expression).</summary>
public static partial class LiensWiki
{
    public static IReadOnlyList<string> NumerosTickets(string contenu) =>
        [.. LienTicket().Matches(contenu).Select(m => m.Groups[1].Value).Distinct(StringComparer.Ordinal)];

    [GeneratedRegex(@"\[\[ticket:([A-Za-z0-9._-]{1,40})\]\]")]
    private static partial Regex LienTicket();
}
