using System.Globalization;
using System.Text;

namespace Gprojet.Backend.Services.Generation;

/// <summary>
/// Fonctions de casse exposées aux templates (<c>pascal</c>, <c>camel</c>, <c>snake</c>, <c>kebab</c>). Découpage en mots : tout caractère non
/// alphanumérique sépare ; une minuscule ou un chiffre suivi d'une majuscule, et la dernière majuscule d'un sigle suivie d'une minuscule
/// (<c>XMLParser</c> → <c>XML</c> + <c>Parser</c>) aussi ; un chiffre reste collé au mot qui le précède. Les accents sont retirés (identifiants ASCII :
/// <c>Tâche</c> → <c>Tache</c>) ; un sigle est traité comme un mot (<c>XML</c> → <c>Xml</c> en PascalCase, convention .NET).
/// </summary>
internal static class FonctionsNommage
{
    public static string Pascal(string? texte) => string.Concat(Mots(texte).Select(Capitaliser));

    public static string Camel(string? texte)
    {
        var mots = Mots(texte);
        return mots.Count == 0 ? "" : mots[0].ToLowerInvariant() + string.Concat(mots.Skip(1).Select(Capitaliser));
    }

    public static string Snake(string? texte) => string.Join('_', Mots(texte).Select(m => m.ToLowerInvariant()));

    public static string Kebab(string? texte) => string.Join('-', Mots(texte).Select(m => m.ToLowerInvariant()));

    private static string Capitaliser(string mot) => char.ToUpperInvariant(mot[0]) + mot[1..].ToLowerInvariant();

    internal static List<string> Mots(string? texte)
    {
        var mots = new List<string>();
        var s = SansAccents(texte ?? "");
        var courant = new StringBuilder();
        for (var i = 0; i < s.Length; i++)
        {
            var c = s[i];
            if (!char.IsAsciiLetterOrDigit(c))
            {
                Couper();
                continue;
            }

            if (courant.Length > 0 && char.IsAsciiLetterUpper(c))
            {
                var precedent = s[i - 1];
                var suivantMinuscule = i + 1 < s.Length && char.IsAsciiLetterLower(s[i + 1]);
                if (char.IsAsciiLetterLower(precedent) || char.IsAsciiDigit(precedent) || (char.IsAsciiLetterUpper(precedent) && suivantMinuscule))
                {
                    Couper();
                }
            }

            courant.Append(c);
        }

        Couper();
        return mots;

        void Couper()
        {
            if (courant.Length > 0)
            {
                mots.Add(courant.ToString());
                courant.Clear();
            }
        }
    }

    private static string SansAccents(string texte)
    {
        var decompose = texte.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(decompose.Length);
        foreach (var c in decompose.Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark))
        {
            sb.Append(c switch { 'œ' => "oe", 'Œ' => "Oe", 'æ' => "ae", 'Æ' => "Ae", _ => c.ToString() });
        }

        return sb.ToString().Normalize(NormalizationForm.FormC);
    }
}
