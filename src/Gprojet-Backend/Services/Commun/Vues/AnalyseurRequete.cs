using System.Globalization;
using Gprojet.Backend.Common;
using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Entities.Commun;

namespace Gprojet.Backend.Services.Commun.Vues;

/// <summary>
/// Analyseur du langage de filtre des vues (descente récursive) :
/// <code>
/// requete     = ou ;   ou = et { "OU" et } ;   et = non { "ET" non } ;   non = "NON" non | "(" ou ")" | comparaison
/// comparaison = champ operateur valeur | champ "DANS" "(" valeur { "," valeur } ")"
/// operateur   = "=" | "!=" | "&lt;" | "&lt;=" | "&gt;" | "&gt;=" | "CONTIENT"
/// </code>
/// Langage fermé : champs, opérateurs et valeurs viennent d'une liste blanche (<see cref="CatalogueChamps"/>), les bornes sont dans <see cref="LimitesVue"/>.
/// Rien de la saisie ne devient du code : elle ne produit qu'un <see cref="NoeudRequete"/>.
/// </summary>
public sealed class AnalyseurRequete
{
    private static readonly string[] MotsReserves = ["ET", "OU", "NON", "DANS", "CONTIENT"];

    private readonly List<Jeton> _jetons;
    private readonly CibleVue _cible;
    private int _rang;
    private int _profondeur;
    private int _conditions;

    private AnalyseurRequete(CibleVue cible, List<Jeton> jetons)
    {
        _cible = cible;
        _jetons = jetons;
    }

    /// <exception cref="ErreurRequeteException">Requête vide, trop longue ou hors langage (message et position).</exception>
    public static NoeudRequete Analyser(CibleVue cible, string? requete)
    {
        if (string.IsNullOrWhiteSpace(requete))
        {
            throw new ErreurRequeteException("La requête est vide", 1);
        }

        if (requete.Length > LimitesVue.RequeteMax)
        {
            throw new ErreurRequeteException($"La requête dépasse {LimitesVue.RequeteMax} caractères", LimitesVue.RequeteMax + 1);
        }

        var analyseur = new AnalyseurRequete(cible, LexeurRequete.Decouper(requete));
        var noeud = analyseur.Ou();
        return analyseur.Courant.Genre == GenreJeton.Fin
            ? noeud
            : throw new ErreurRequeteException($"« {analyseur.Courant.Texte} » inattendu : « ET », « OU » ou la fin de la requête étaient attendus", analyseur.Courant.Position);
    }

    private Jeton Courant => _jetons[_rang];

    private bool EstMot(string mot) => Courant.Genre == GenreJeton.Mot && string.Equals(Courant.Texte, mot, StringComparison.OrdinalIgnoreCase);

    private bool EstSymbole(string symbole) => Courant.Genre == GenreJeton.Symbole && Courant.Texte == symbole;

    private NoeudRequete Ou()
    {
        var gauche = Et();
        while (EstMot("OU"))
        {
            _rang++;
            gauche = new NoeudRequete.Ou(gauche, Et());
        }

        return gauche;
    }

    private NoeudRequete Et()
    {
        var gauche = Non();
        while (EstMot("ET"))
        {
            _rang++;
            gauche = new NoeudRequete.Et(gauche, Non());
        }

        return gauche;
    }

    private NoeudRequete Non()
    {
        if (EstMot("NON"))
        {
            Descendre();
            _rang++;
            var operande = Non();
            _profondeur--;
            return new NoeudRequete.Non(operande);
        }

        if (EstSymbole("("))
        {
            Descendre();
            _rang++;
            var interieur = Ou();
            if (!EstSymbole(")"))
            {
                throw new ErreurRequeteException("Parenthèse fermante « ) » attendue", Courant.Position);
            }

            _rang++;
            _profondeur--;
            return interieur;
        }

        return Comparaison();
    }

    private void Descendre()
    {
        if (++_profondeur > LimitesVue.ProfondeurMax)
        {
            throw new ErreurRequeteException($"Imbrication trop profonde (au plus {LimitesVue.ProfondeurMax} niveaux)", Courant.Position);
        }
    }

    private NoeudRequete.Comparaison Comparaison()
    {
        if (++_conditions > LimitesVue.ConditionsMax)
        {
            throw new ErreurRequeteException($"Trop de conditions (au plus {LimitesVue.ConditionsMax})", Courant.Position);
        }

        var champ = LireChamp();
        var operateur = LireOperateur(champ);
        if (operateur == OperateurRequete.Dans)
        {
            return new NoeudRequete.Comparaison(champ, operateur, LireListe(champ));
        }

        return new NoeudRequete.Comparaison(champ, operateur, [LireValeur(champ)]);
    }

    private ChampFiltrable LireChamp()
    {
        var t = Courant;
        if (t.Genre != GenreJeton.Mot)
        {
            throw new ErreurRequeteException(t.Genre == GenreJeton.Fin ? "Un nom de champ est attendu" : $"Un nom de champ est attendu, pas « {t.Texte} »", t.Position);
        }

        if (!CatalogueChamps.TryGet(_cible, t.Texte, out var champ))
        {
            var noms = string.Join(", ", CatalogueChamps.Pour(_cible).Select(c => c.Nom));
            throw new ErreurRequeteException($"Champ inconnu « {t.Texte} ». Champs disponibles : {noms}", t.Position);
        }

        _rang++;
        return champ;
    }

    private OperateurRequete LireOperateur(ChampFiltrable champ)
    {
        var t = Courant;
        OperateurRequete? operateur = t.Genre switch
        {
            GenreJeton.Symbole => t.Texte switch
            {
                "=" => OperateurRequete.Egal,
                "!=" => OperateurRequete.Different,
                "<" => OperateurRequete.Inferieur,
                "<=" => OperateurRequete.InferieurOuEgal,
                ">" => OperateurRequete.Superieur,
                ">=" => OperateurRequete.SuperieurOuEgal,
                _ => null,
            },
            GenreJeton.Mot when t.Texte.Equals("CONTIENT", StringComparison.OrdinalIgnoreCase) => OperateurRequete.Contient,
            GenreJeton.Mot when t.Texte.Equals("DANS", StringComparison.OrdinalIgnoreCase) => OperateurRequete.Dans,
            _ => null,
        };

        if (operateur is not { } o)
        {
            throw new ErreurRequeteException(
                t.Genre == GenreJeton.Fin ? $"Un opérateur est attendu après « {champ.Nom} »" : $"Opérateur attendu après « {champ.Nom} » (=, !=, <, <=, >, >=, CONTIENT, DANS), pas « {t.Texte} »", t.Position);
        }

        if (!Admis(champ.Type, o))
        {
            throw new ErreurRequeteException($"L'opérateur « {t.Texte} » ne s'applique pas au champ « {champ.Nom} » ({champ.Type.ToString().ToLowerInvariant()})", t.Position);
        }

        _rang++;
        return o;
    }

    private static bool Admis(TypeChamp type, OperateurRequete op) => type switch
    {
        TypeChamp.Texte => op is OperateurRequete.Egal or OperateurRequete.Different or OperateurRequete.Contient or OperateurRequete.Dans,
        TypeChamp.Booleen or TypeChamp.Agent => op is OperateurRequete.Egal or OperateurRequete.Different,
        _ => op != OperateurRequete.Contient,
    };

    private List<object> LireListe(ChampFiltrable champ)
    {
        if (!EstSymbole("("))
        {
            throw new ErreurRequeteException("« ( » attendue après DANS", Courant.Position);
        }

        _rang++;
        var valeurs = new List<object>();
        do
        {
            if (valeurs.Count >= LimitesVue.ValeursMax)
            {
                throw new ErreurRequeteException($"Trop de valeurs (au plus {LimitesVue.ValeursMax})", Courant.Position);
            }

            valeurs.Add(LireValeur(champ));
        }
        while (EstSymbole(",") && ++_rang > 0);

        if (!EstSymbole(")"))
        {
            throw new ErreurRequeteException("« , » ou « ) » attendue", Courant.Position);
        }

        _rang++;
        return valeurs;
    }

    private object LireValeur(ChampFiltrable champ)
    {
        var t = Courant;
        if (t.Genre is not (GenreJeton.Mot or GenreJeton.Chaine))
        {
            throw new ErreurRequeteException(t.Genre == GenreJeton.Fin ? $"Une valeur est attendue pour « {champ.Nom} »" : $"Une valeur est attendue pour « {champ.Nom} », pas « {t.Texte} »", t.Position);
        }

        if (t.Genre == GenreJeton.Mot && MotsReserves.Contains(t.Texte, StringComparer.OrdinalIgnoreCase))
        {
            throw new ErreurRequeteException($"« {t.Texte} » est un mot réservé : mettez-le entre guillemets pour l'utiliser comme valeur", t.Position);
        }

        var valeur = Convertir(champ, t);
        _rang++;
        return valeur;
    }

    private static object Convertir(ChampFiltrable champ, Jeton t)
    {
        var mot = t.Genre == GenreJeton.Mot;
        switch (champ.Type)
        {
            case TypeChamp.Texte:
                return t.Texte.Length <= LimitesVue.ValeurTexteMax
                    ? t.Texte
                    : throw new ErreurRequeteException($"Valeur trop longue (au plus {LimitesVue.ValeurTexteMax} caractères)", t.Position);

            case TypeChamp.Nombre:
                return mot && decimal.TryParse(t.Texte, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var n)
                    ? n
                    : throw new ErreurRequeteException($"« {t.Texte} » n'est pas un nombre (exemple : 12.5) pour « {champ.Nom} »", t.Position);

            case TypeChamp.Date:
                if (mot && t.Texte.Equals("AUJOURDHUI", StringComparison.OrdinalIgnoreCase))
                {
                    return ValeurSpeciale.Aujourdhui;
                }

                return DateOnly.TryParseExact(t.Texte, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d)
                    ? d
                    : throw new ErreurRequeteException($"« {t.Texte} » n'est pas une date : écrire AAAA-MM-JJ ou AUJOURDHUI pour « {champ.Nom} »", t.Position);

            case TypeChamp.Booleen:
                return t.Texte.ToUpperInvariant() switch
                {
                    "VRAI" => true,
                    "FAUX" => false,
                    _ => throw new ErreurRequeteException($"« {t.Texte} » n'est pas un booléen : VRAI ou FAUX pour « {champ.Nom} »", t.Position),
                };

            case TypeChamp.Agent:
                return mot && t.Texte.ToUpperInvariant() switch { "MOI" => (object)ValeurSpeciale.Moi, "VIDE" => ValeurSpeciale.Vide, _ => null } is { } special
                    ? special
                    : throw new ErreurRequeteException($"« {t.Texte} » n'est pas admis pour « {champ.Nom} » : MOI ou VIDE", t.Position);

            default:
                var valeurs = ValeursEnum(champ.TypeEnum!);
                return valeurs.FirstOrDefault(v => ValeurEnumSql.VersSql(v).Equals(t.Texte, StringComparison.OrdinalIgnoreCase)) is { } e
                    ? e
                    : throw new ErreurRequeteException($"« {t.Texte} » n'est pas une valeur de « {champ.Nom} ». Valeurs : {string.Join(", ", valeurs.Select(ValeurEnumSql.VersSql))}", t.Position);
        }
    }

    /// <summary>Membres de l'énumération du champ, dans l'ordre de déclaration (ordre des comparaisons <c>&lt;</c>, <c>&gt;=</c>…).</summary>
    public static IReadOnlyList<Enum> ValeursEnum(Type typeEnum) =>
        [.. Enum.GetValues(typeEnum).Cast<Enum>().OrderBy(v => Convert.ToInt32(v, CultureInfo.InvariantCulture))];
}
