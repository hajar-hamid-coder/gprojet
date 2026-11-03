using System.Globalization;
using System.Text;

namespace Gprojet.Backend.Services.Generation;

/// <summary>
/// Insertion sûre d'un texte saisi dans du code généré (fonctions <c>chaine_cs</c> et <c>commentaire</c> des templates) : un libellé ou une expression
/// du modèle ne peut ni fermer la chaîne ou le commentaire qui l'accueille, ni injecter une ligne de code.
/// </summary>
internal static class FonctionsTexte
{
    /// <summary>Littéral chaîne C# entre guillemets : <c>"</c> et <c>\</c> échappés, tout caractère de contrôle en <c>\uXXXX</c> (jamais <c>\x</c>, de longueur variable).</summary>
    public static string ChaineCs(string? texte)
    {
        var sb = new StringBuilder("\"");
        foreach (var c in texte ?? "")
        {
            sb.Append(c switch
            {
                '"' => "\\\"",
                '\\' => "\\\\",
                _ when char.IsControl(c) || c is (char)0x2028 or (char)0x2029 => "\\u" + ((int)c).ToString("x4", CultureInfo.InvariantCulture),
                _ => c.ToString(),
            });
        }

        return sb.Append('"').ToString();
    }

    /// <summary>Texte d'un commentaire XML (<c>///</c>) sur une seule ligne : blancs et retours à la ligne réduits à une espace, <c>&amp; &lt; &gt;</c> échappés.</summary>
    public static string Commentaire(string? texte)
    {
        var mots = (texte ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return string.Join(' ', mots.Select(m => new string([.. m.Where(c => !char.IsControl(c))])).Where(m => m.Length > 0))
            .Replace("&", "&amp;", StringComparison.Ordinal).Replace("<", "&lt;", StringComparison.Ordinal).Replace(">", "&gt;", StringComparison.Ordinal);
    }
}
