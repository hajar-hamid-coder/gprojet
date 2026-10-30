using System.Text;
using System.Text.RegularExpressions;
using Gprojet.Backend.Common;

namespace Gprojet.Backend.Services.Modelisation;

/// <summary>
/// Génération du MPD : script DDL PostgreSQL d'un MLD (<see cref="TableCalculee"/>), composant pur et déterministe, sans accès base et sans
/// dériver aucun nom (tables, colonnes, contraintes et types viennent du MLD). Style de <c>database/01-schema.sql</c> :
/// <list type="bullet">
/// <item>schémas (<c>CREATE SCHEMA IF NOT EXISTS</c>), puis tables triées (schéma, nom) : colonnes dans leur ordre, <c>NOT NULL</c>, <c>DEFAULT</c>,
/// <c>PRIMARY KEY</c> (colonnes clés), CHECK d'énumération nommés ; la concurrence est la colonne système <c>xmin</c> (aucune colonne) ;</item>
/// <item>unicité : index uniques, partiels <c>WHERE NOT est_supprime</c> quand la table a la suppression logique ;</item>
/// <item>clés étrangères en fin de script (références circulaires et réflexives), chacune supprimée puis recréée.</item>
/// </list>
/// Réexécutable sur la même base (<c>IF NOT EXISTS</c>) : une table existante n'est pas modifiée (ce n'est pas une migration).
/// Identifiants entre guillemets s'ils ne sont pas en snake_case ou sont des mots réservés PostgreSQL. Aucune date ni identifiant dans le texte :
/// deux générations d'un même MLD sont identiques octet par octet, quel que soit l'ordre des éléments en entrée.
/// </summary>
internal static partial class GenerateurMpdPostgres
{
    /// <summary>Mots réservés PostgreSQL 18 : <c>pg_get_keywords()</c>, catégories R et T (interdits comme nom de table ou de colonne).</summary>
    internal static readonly IReadOnlySet<string> Reserves = new HashSet<string>(StringComparer.Ordinal)
    {
        "all", "analyse", "analyze", "and", "any", "array", "as", "asc", "asymmetric", "authorization", "binary", "both", "case", "cast", "check",
        "collate", "collation", "column", "concurrently", "constraint", "create", "cross", "current_catalog", "current_date", "current_role",
        "current_schema", "current_time", "current_timestamp", "current_user", "default", "deferrable", "desc", "distinct", "do", "else", "end",
        "except", "false", "fetch", "for", "foreign", "freeze", "from", "full", "grant", "group", "having", "ilike", "in", "initially", "inner",
        "intersect", "into", "is", "isnull", "join", "lateral", "leading", "left", "like", "limit", "localtime", "localtimestamp", "natural", "not",
        "notnull", "null", "offset", "on", "only", "or", "order", "outer", "overlaps", "placing", "primary", "references", "returning", "right",
        "select", "session_user", "similar", "some", "symmetric", "system_user", "table", "tablesample", "then", "to", "trailing", "true", "union",
        "unique", "user", "using", "variadic", "verbose", "when", "where", "window", "with",
    };

    public static string Generer(IEnumerable<TableCalculee> mld)
    {
        ArgumentNullException.ThrowIfNull(mld);
        var tables = mld.OrderBy(t => t.Schema, StringComparer.Ordinal).ThenBy(t => t.Nom, StringComparer.Ordinal).ToList();
        var sql = new StringBuilder();
        Ligne(sql, "-- =============================================================================");
        Ligne(sql, "-- MPD PostgreSQL généré depuis le MLD par GestionProjet : ne pas modifier à la main.");
        Ligne(sql, "--   * PK id uuid DEFAULT uuidv7() ; concurrence optimiste : colonne système xmin");
        Ligne(sql, "--   * Unicité : index uniques, partiels WHERE NOT est_supprime (suppression logique)");
        Ligne(sql, "--   * Clés étrangères en fin de script (références circulaires et réflexives)");
        Ligne(sql, "--   * Réexécutable : IF NOT EXISTS, une table existante n'est pas modifiée");
        Ligne(sql, $"-- Tables : {tables.Count} ; clés étrangères : {tables.Sum(t => t.ClesEtrangeres.Count)}");
        Ligne(sql, "-- =============================================================================");
        Ligne(sql);
        foreach (var schema in tables.Select(t => t.Schema).Distinct())
        {
            Ligne(sql, $"CREATE SCHEMA IF NOT EXISTS {Identifiant(schema)};");
        }

        foreach (var t in tables)
        {
            Ligne(sql);
            Table(sql, t);
        }

        var cles = tables.SelectMany(t => t.ClesEtrangeres.Select(k => (Table: t, Cle: k))).OrderBy(x => x.Table.Schema, StringComparer.Ordinal)
            .ThenBy(x => x.Table.Nom, StringComparer.Ordinal).ThenBy(x => x.Cle.Nom, StringComparer.Ordinal).ThenBy(x => x.Cle.Colonne, StringComparer.Ordinal).ToList();
        if (cles.Count > 0)
        {
            Ligne(sql);
            Ligne(sql, "-- Clés étrangères");
        }

        foreach (var (t, k) in cles)
        {
            var nom = Identifiant(k.Nom);
            Ligne(sql, $"ALTER TABLE {Qualifie(t.Schema, t.Nom)} DROP CONSTRAINT IF EXISTS {nom}, ADD CONSTRAINT {nom} FOREIGN KEY ({Identifiant(k.Colonne)}) "
                       + $"REFERENCES {Qualifie(k.SchemaReference, k.TableReference)} ({Identifiant(k.ColonneReference)}) ON DELETE {ValeurEnumSql.VersSql(k.OnDelete).Replace('_', ' ')};");
        }

        return sql.ToString();
    }

    private static void Table(StringBuilder sql, TableCalculee t)
    {
        var colonnes = t.Colonnes.OrderBy(c => c.Ordre).ThenBy(c => c.Nom, StringComparer.Ordinal).ToList();
        var lignes = colonnes.Select(c => $"{Identifiant(c.Nom)} {Type(t, c)}{(c.EstNullable ? "" : " NOT NULL")}{(c.ValeurDefaut is { } d ? " DEFAULT " + Defaut(t, c, d) : "")}").ToList();
        var pk = colonnes.Where(c => c.EstClePrimaire).Select(c => Identifiant(c.Nom)).ToList();
        if (pk.Count > 0)
        {
            lignes.Add($"PRIMARY KEY ({string.Join(", ", pk)})");
        }

        var contraintes = t.Contraintes.OrderBy(c => c.Nom, StringComparer.Ordinal).ThenBy(c => string.Join(",", c.Colonnes), StringComparer.Ordinal).ToList();
        lignes.AddRange(contraintes.Where(c => c.Type == TypeContrainte.Check).Select(c => $"CONSTRAINT {Identifiant(c.Nom)} CHECK ({Renommer(c, Identifiant).Expression})"));
        Ligne(sql, $"CREATE TABLE IF NOT EXISTS {Qualifie(t.Schema, t.Nom)} (");
        Ligne(sql, string.Join(",\n", lignes.Select(l => "    " + l)));
        Ligne(sql, ");");
        var partiel = t.Colonnes.Any(c => c.Nom == "est_supprime") ? " WHERE NOT est_supprime" : "";
        foreach (var u in contraintes.Where(c => c.Type == TypeContrainte.Unique))
        {
            Ligne(sql, $"CREATE UNIQUE INDEX IF NOT EXISTS {Identifiant(u.Nom)} ON {Qualifie(t.Schema, t.Nom)} ({string.Join(", ", u.Colonnes.Select(Identifiant))}){partiel};");
        }
    }

    /// <summary>
    /// Colonnes de la contrainte passées par <paramref name="nom"/>, y compris en tête d'un CHECK d'énumération du MLD (<c>colonne IN (…)</c>) ;
    /// toute autre expression est reprise telle quelle.
    /// </summary>
    internal static ContrainteCalculee Renommer(ContrainteCalculee c, Func<string, string> nom) => c with
    {
        Colonnes = [.. c.Colonnes.Select(nom)],
        Expression = c.Expression is { } e && c.Colonnes.Count == 1 && e.StartsWith(c.Colonnes[0] + " IN (", StringComparison.Ordinal)
            ? nom(c.Colonnes[0]) + e[c.Colonnes[0].Length..]
            : c.Expression,
    };

    /// <summary>Type physique (éventuellement surchargé) : liste blanche de types PostgreSQL, rien d'autre (ni contrainte ni mot ajouté).</summary>
    private static string Type(TableCalculee t, ColonneCalculee c) => TypeValide().IsMatch(c.TypePhysique)
        ? c.TypePhysique
        : throw new RegleMetierException($"Type physique non admis pour la colonne {t.Schema}.{t.Nom}.{c.Nom} : « {c.TypePhysique} » "
                                          + "(integer, bigint, smallint, numeric(p,s), varchar(n), text, boolean, date, time, timestamp, timestamptz, uuid, jsonb, bytea, "
                                          + "double precision, real, éventuellement suivis de []).");

    /// <summary>
    /// Valeur par défaut (éventuellement surchargée) : liste blanche — nombre signé, <c>true</c>, <c>false</c>, <c>null</c>, texte entre apostrophes
    /// (apostrophes internes doublées), <c>now()</c>, <c>current_date</c>, <c>current_timestamp</c>, <c>uuidv7()</c>, <c>gen_random_uuid()</c>.
    /// </summary>
    private static string Defaut(TableCalculee t, ColonneCalculee c, string d) => DefautValide().IsMatch(d)
        ? d
        : throw new RegleMetierException($"Valeur par défaut non admise pour la colonne {t.Schema}.{t.Nom}.{c.Nom} : « {d} » (nombre, true, false, null, "
                                          + "texte entre apostrophes, now(), current_date, current_timestamp, uuidv7() ou gen_random_uuid()).");

    /// <summary>Identifiant tel quel s'il est en snake_case et non réservé, sinon entre guillemets (guillemets internes doublés).</summary>
    internal static string Identifiant(string nom) =>
        SnakeCase().IsMatch(nom) && !Reserves.Contains(nom) ? nom : "\"" + nom.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"";

    private static string Qualifie(string schema, string nom) => $"{Identifiant(schema)}.{Identifiant(nom)}";

    private static void Ligne(StringBuilder sql, string texte = "") => sql.Append(texte).Append('\n');

    [GeneratedRegex(@"^[a-z_][a-z0-9_]*\z")]
    private static partial Regex SnakeCase();

    [GeneratedRegex(@"^(integer|bigint|smallint|numeric(\([0-9]+(, ?[0-9]+)?\))?|varchar(\([0-9]+\))?|text|boolean|date|time|timestamp( with(out)? time zone)?|timestamptz"
                    + @"|uuid|jsonb|bytea|double precision|real)(\[\])?\z")]
    private static partial Regex TypeValide();

    /// <summary>Liste blanche des valeurs par défaut ; identique à <c>ReglesModelisation.MotifValeurDefautSql</c> (validation à la saisie).</summary>
    internal const string MotifDefaut =
        @"^([+-]?[0-9]+(\.[0-9]+)?|true|false|null|'([^']|'')*'|now\(\)|current_date|current_timestamp|uuidv7\(\)|gen_random_uuid\(\))\z";

    [GeneratedRegex(MotifDefaut, RegexOptions.IgnoreCase)]
    private static partial Regex DefautValide();
}
