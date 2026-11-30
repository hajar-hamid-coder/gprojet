using System.Text;

namespace Gprojet.Backend.Services.Commun.Vues;

/// <summary>Découpe la requête en jetons ; tout caractère hors du jeu ci-dessous est refusé, avec sa position.</summary>
internal static class LexeurRequete
{
    public static List<Jeton> Decouper(string texte)
    {
        var jetons = new List<Jeton>();
        var i = 0;
        while (i < texte.Length)
        {
            var c = texte[i];
            var debut = i + 1;
            if (char.IsWhiteSpace(c))
            {
                i++;
            }
            else if (c is '(' or ')' or ',' or '=')
            {
                jetons.Add(new(GenreJeton.Symbole, c.ToString(), debut));
                i++;
            }
            else if (c is '<' or '>' or '!')
            {
                var avecEgal = i + 1 < texte.Length && texte[i + 1] == '=';
                if (c == '!' && !avecEgal)
                {
                    throw new ErreurRequeteException("« ! » doit être suivi de « = » (différent de)", debut);
                }

                jetons.Add(new(GenreJeton.Symbole, avecEgal ? texte.Substring(i, 2) : c.ToString(), debut));
                i += avecEgal ? 2 : 1;
            }
            else if (c == '"')
            {
                (var valeur, i) = LireChaine(texte, i);
                jetons.Add(new(GenreJeton.Chaine, valeur, debut));
            }
            else if (EstCaractereDeMot(c))
            {
                var fin = i;
                while (fin < texte.Length && EstCaractereDeMot(texte[fin]))
                {
                    fin++;
                }

                jetons.Add(new(GenreJeton.Mot, texte[i..fin], debut));
                i = fin;
            }
            else
            {
                throw new ErreurRequeteException($"Caractère inattendu « {c} »", debut);
            }
        }

        jetons.Add(new(GenreJeton.Fin, "", texte.Length + 1));
        return jetons;
    }

    private static bool EstCaractereDeMot(char c) => char.IsLetterOrDigit(c) || c is '_' or '-' or '.';

    /// <summary>Lit une chaîne entre guillemets (deux guillemets = un guillemet) ; renvoie sa valeur et l'indice qui suit le guillemet fermant.</summary>
    private static (string Valeur, int Suite) LireChaine(string texte, int debut)
    {
        var sb = new StringBuilder();
        for (var i = debut + 1; i < texte.Length; i++)
        {
            if (texte[i] != '"')
            {
                sb.Append(texte[i]);
            }
            else if (i + 1 < texte.Length && texte[i + 1] == '"')
            {
                sb.Append('"');
                i++;
            }
            else
            {
                return (sb.ToString(), i + 1);
            }
        }

        throw new ErreurRequeteException("Guillemet fermant manquant", debut + 1);
    }
}
