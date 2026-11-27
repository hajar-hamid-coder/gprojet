using System.Text;
using Gprojet.Backend.Common;

namespace Gprojet.Backend.Services.Planification.Importation;

/// <summary>CSV (RFC 4180 : guillemets, guillemets doublés, retours à la ligne dans un champ) ; séparateur détecté sur la première ligne (, ; tabulation).</summary>
public static class LecteurCsv
{
    private static readonly char[] Separateurs = [',', ';', (char)9];
    private static readonly char[] FinsDeLigne = [(char)13, (char)10];

    public static List<string[]> Lire(string texte)
    {
        texte = texte.TrimStart((char)0xFEFF);
        var fin = texte.IndexOfAny(FinsDeLigne);
        var entete = fin < 0 ? texte : texte[..fin];
        var sep = Separateurs.MaxBy(c => entete.Count(x => x == c));
        var lignes = new List<string[]>();
        var ligne = new List<string>();
        var champ = new StringBuilder();
        var guillemets = false;
        for (var i = 0; i < texte.Length; i++)
        {
            var c = texte[i];
            if (guillemets)
            {
                if (c != '"')
                {
                    champ.Append(c);
                }
                else if (i + 1 < texte.Length && texte[i + 1] == '"')
                {
                    champ.Append('"');
                    i++;
                }
                else
                {
                    guillemets = false;
                }

                continue;
            }

            if (c == '"' && champ.Length == 0)
            {
                guillemets = true;
            }
            else if (c == sep)
            {
                ligne.Add(champ.ToString());
                champ.Clear();
                if (ligne.Count > LimitesLecture.ColonnesMax)
                {
                    throw new RequeteInvalideException("Le fichier a trop de colonnes.");
                }
            }
            else if (c is '\r' or '\n')
            {
                if (c == '\r' && i + 1 < texte.Length && texte[i + 1] == '\n')
                {
                    i++;
                }

                Terminer(lignes, ligne, champ);
            }
            else
            {
                champ.Append(c);
            }
        }

        if (champ.Length > 0 || ligne.Count > 0)
        {
            Terminer(lignes, ligne, champ);
        }

        return lignes;
    }

    private static void Terminer(List<string[]> lignes, List<string> ligne, StringBuilder champ)
    {
        ligne.Add(champ.ToString());
        champ.Clear();
        if (ligne.Any(v => v.Length > 0))
        {
            lignes.Add([.. ligne]);
        }

        ligne.Clear();
        if (lignes.Count > LimitesLecture.ElementsMax + 1)
        {
            throw new RequeteInvalideException($"Le fichier dépasse {LimitesLecture.ElementsMax} lignes.");
        }
    }
}
