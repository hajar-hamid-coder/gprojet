using System.Globalization;
using System.Text;

namespace Gprojet.Backend.Common.Gitlab;

/// <summary>Nom de branche d'un ticket : <c>feature/&lt;numéro en minuscules&gt;-&lt;slug du titre&gt;</c> (slug ASCII, tirets, 40 caractères au plus ; « ticket » si le titre n'en donne aucun).</summary>
public static class NomBrancheTicket
{
    private const int LongueurSlugMax = 40;

    public static string Prefixe(string numero) => $"feature/{numero.ToLowerInvariant()}-";

    public static string Generer(string numero, string titre) => Prefixe(numero) + Slug(titre);

    public static string Slug(string titre)
    {
        var sb = new StringBuilder();
        foreach (var c in titre.ToLowerInvariant().Replace("œ", "oe").Replace("æ", "ae").Normalize(NormalizationForm.FormD))
        {
            if (c is >= 'a' and <= 'z' or >= '0' and <= '9')
            {
                sb.Append(c);
            }
            else if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark && sb.Length > 0 && sb[^1] != '-')
            {
                sb.Append('-');
            }
        }

        var slug = sb.ToString().Trim('-');
        slug = slug.Length > LongueurSlugMax ? slug[..LongueurSlugMax].Trim('-') : slug;
        return slug.Length == 0 ? "ticket" : slug;
    }
}
