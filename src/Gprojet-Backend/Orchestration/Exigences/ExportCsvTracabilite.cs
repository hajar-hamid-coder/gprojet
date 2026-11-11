using System.Text;
using Gprojet.Backend.Contracts.Exigences;

namespace Gprojet.Backend.Orchestration.Exigences;

/// <summary>
/// Export CSV de la matrice (RFC 4180) : UTF-8 avec BOM (Excel), séparateur point-virgule (Excel en locale française), fins de ligne CRLF, en-têtes français.
/// Toute cellule est protégée contre l'injection de formules (valeur commençant par =, +, -, @, tabulation ou retour chariot : préfixée d'une apostrophe)
/// puis mise entre guillemets si elle contient le séparateur, un guillemet (doublé) ou un retour à la ligne.
/// </summary>
public static class ExportCsvTracabilite
{
    public const char Separateur = ';';
    public const string TypeMime = "text/csv; charset=utf-8";
    public const string NonDisponible = "non disponible";

    private static readonly string[] EnTetes =
        ["Exigence", "Titre", "Type", "Statut", "Couverture", "Cas d'utilisation", "Écrans", "Entités", "Tickets", "Tests", "Merge requests", "Règles de gestion"];

    public static byte[] Generer(MatriceTracabiliteDto matrice)
    {
        ArgumentNullException.ThrowIfNull(matrice);
        var b = new StringBuilder();
        Ligne(b, EnTetes);
        foreach (var l in matrice.Lignes)
        {
            Ligne(b, [l.Code, l.Titre, Type(l.TypeExigence), Statut(l.Statut), Couverture(l.Couverture), NonDisponible,
                Liste(l.Ecrans), Liste(l.Entites), Liste(l.Tickets), NonDisponible, Liste(l.MergeRequests), Liste(l.ReglesGestion)]);
        }

        return [.. Encoding.UTF8.GetPreamble(), .. Encoding.UTF8.GetBytes(b.ToString())];
    }

    /// <summary>Nom de fichier sûr : lettres, chiffres ASCII, tiret et soulignement uniquement.</summary>
    public static string NomFichier(string codeProjet)
    {
        var propre = new string([.. codeProjet.Select(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_' ? c : '_')]).Trim('_');
        return $"tracabilite-{(propre.Length == 0 ? "projet" : propre)}.csv";
    }

    public static string Cellule(string valeur)
    {
        var v = valeur.Length > 0 && valeur[0] is '=' or '+' or '-' or '@' or '\t' or '\r' ? "'" + valeur : valeur;
        return v.AsSpan().IndexOfAny([Separateur, '"', '\r', '\n']) >= 0 ? $"\"{v.Replace("\"", "\"\"", StringComparison.Ordinal)}\"" : v;
    }

    private static void Ligne(StringBuilder b, IEnumerable<string> cellules) => b.AppendJoin(Separateur, cellules.Select(Cellule)).Append("\r\n");

    private static string Liste(IReadOnlyList<ElementTraceDto> elements) => string.Join(", ", elements.Select(e => e.Code));

    private static string Type(TypeDeExigence t) => t == TypeDeExigence.Fonctionnelle ? "Fonctionnelle" : "Non fonctionnelle";

    private static string Statut(StatutDeExigence s) => s switch
    {
        StatutDeExigence.Brouillon => "Brouillon",
        StatutDeExigence.AValider => "À valider",
        StatutDeExigence.Validee => "Validée",
        StatutDeExigence.Rejetee => "Rejetée",
        _ => "Obsolète",
    };

    private static string Couverture(StatutDeCouverture c) => c switch
    {
        StatutDeCouverture.Couverte => "Couverte",
        StatutDeCouverture.Incomplete => "Incomplète",
        _ => "Non concernée",
    };
}
