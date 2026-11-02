using Gprojet.Backend.Common.Modelisation;
using Npgsql;

namespace Gprojet.Backend.Infrastructure.Modelisation;

/// <summary>
/// Lecture du catalogue (<c>pg_catalog</c>) d'une base PostgreSQL pour la rétro-ingénierie (P10-T05) : tables ordinaires et partitionnées des schémas
/// utilisateur (hors <c>pg_*</c>, <c>information_schema</c>, schémas techniques exclus et table <c>__EFMigrationsHistory</c>), colonnes, clé primaire,
/// clés étrangères, unicités sur colonnes (contraintes et index uniques, partiels compris), CHECK. Service interne : la connexion est fournie par
/// l'appelant (aucune chaîne de connexion venue d'une requête HTTP).
/// </summary>
public static class LecteurCataloguePostgres
{
    /// <summary>Schémas techniques ignorés par défaut (ordonnanceur Quartz).</summary>
    public static readonly IReadOnlyList<string> SchemasTechniques = ["quartz"];

    private const string FiltreTables = """
        c.relkind IN ('r', 'p') AND NOT c.relispartition AND n.nspname NOT LIKE 'pg\_%' AND n.nspname <> 'information_schema'
        AND n.nspname <> ALL(@exclus) AND c.relname <> '__EFMigrationsHistory'
        """;

    /// <summary>Tables triées par schéma puis nom ; <paramref name="connexion"/> doit être ouverte.</summary>
    public static async Task<IReadOnlyList<TableCatalogue>> LireAsync(NpgsqlConnection connexion, IReadOnlyList<string>? schemasExclus = null, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(connexion);
        var exclus = (schemasExclus ?? SchemasTechniques).ToArray();

        var tables = new List<(uint Oid, string Schema, string Nom)>();
        await LireAsync(connexion, exclus, $"""
            SELECT c.oid, n.nspname, c.relname FROM pg_class c JOIN pg_namespace n ON n.oid = c.relnamespace
            WHERE {FiltreTables} ORDER BY n.nspname COLLATE "C", c.relname COLLATE "C"
            """, l => tables.Add((l.GetFieldValue<uint>(0), l.GetString(1), l.GetString(2))), ct);

        var colonnes = new List<(uint Oid, ColonneCatalogue Colonne)>();
        await LireAsync(connexion, exclus, $"""
            SELECT a.attrelid, a.attname, format_type(a.atttypid, a.atttypmod), NOT a.attnotnull,
                   CASE WHEN a.attidentity = '' THEN pg_get_expr(d.adbin, d.adrelid) END, a.attgenerated <> ''
            FROM pg_attribute a JOIN pg_class c ON c.oid = a.attrelid JOIN pg_namespace n ON n.oid = c.relnamespace
            LEFT JOIN pg_attrdef d ON d.adrelid = a.attrelid AND d.adnum = a.attnum
            WHERE {FiltreTables} AND a.attnum > 0 AND NOT a.attisdropped ORDER BY a.attrelid, a.attnum
            """, l => colonnes.Add((l.GetFieldValue<uint>(0),
                new ColonneCatalogue(l.GetString(1), l.GetString(2), l.GetBoolean(3), l.IsDBNull(4) ? null : l.GetString(4), l.GetBoolean(5)))), ct);

        // Contraintes p, f, c ; colonnes dans l'ordre de la clé.
        var contraintes = new List<(uint Oid, char Type, string Nom, string[] Colonnes, string? SchemaCible, string? TableCible, string[] Cibles, char Suppression, string Definition)>();
        await LireAsync(connexion, exclus, $"""
            SELECT k.conrelid, k.contype, k.conname,
                   ARRAY(SELECT a.attname FROM unnest(k.conkey) WITH ORDINALITY u(num, i) JOIN pg_attribute a ON a.attrelid = k.conrelid AND a.attnum = u.num ORDER BY u.i),
                   fn.nspname, fc.relname,
                   ARRAY(SELECT a.attname FROM unnest(k.confkey) WITH ORDINALITY u(num, i) JOIN pg_attribute a ON a.attrelid = k.confrelid AND a.attnum = u.num ORDER BY u.i),
                   k.confdeltype, pg_get_constraintdef(k.oid)
            FROM pg_constraint k JOIN pg_class c ON c.oid = k.conrelid JOIN pg_namespace n ON n.oid = c.relnamespace
            LEFT JOIN pg_class fc ON fc.oid = k.confrelid LEFT JOIN pg_namespace fn ON fn.oid = fc.relnamespace
            WHERE {FiltreTables} AND k.contype IN ('p', 'f', 'c') ORDER BY k.conrelid, k.conname COLLATE "C"
            """, l => contraintes.Add((l.GetFieldValue<uint>(0), l.GetChar(1), l.GetString(2), l.GetFieldValue<string[]>(3),
                l.IsDBNull(4) ? null : l.GetString(4), l.IsDBNull(5) ? null : l.GetString(5), l.GetFieldValue<string[]>(6), l.GetChar(7), l.GetString(8))), ct);

        // Index uniques hors clé primaire et hors expressions (les contraintes UNIQUE ont le leur).
        var unicites = new List<(uint Oid, UniciteCatalogue Unicite)>();
        await LireAsync(connexion, exclus, $"""
            SELECT i.indrelid, ic.relname,
                   ARRAY(SELECT a.attname FROM unnest(i.indkey::int2[]) WITH ORDINALITY u(num, o) JOIN pg_attribute a ON a.attrelid = i.indrelid AND a.attnum = u.num ORDER BY u.o)
            FROM pg_index i JOIN pg_class ic ON ic.oid = i.indexrelid JOIN pg_class c ON c.oid = i.indrelid JOIN pg_namespace n ON n.oid = c.relnamespace
            WHERE {FiltreTables} AND i.indisunique AND NOT i.indisprimary AND i.indexprs IS NULL AND NOT (0 = ANY(i.indkey::int2[]))
            ORDER BY i.indrelid, ic.relname COLLATE "C"
            """, l => unicites.Add((l.GetFieldValue<uint>(0), new UniciteCatalogue(l.GetString(1), l.GetFieldValue<string[]>(2)))), ct);

        return [.. tables.Select(t => new TableCatalogue(
            t.Schema, t.Nom,
            [.. colonnes.Where(c => c.Oid == t.Oid).Select(c => c.Colonne)],
            contraintes.FirstOrDefault(k => k.Oid == t.Oid && k.Type == 'p').Colonnes ?? [],
            [.. contraintes.Where(k => k.Oid == t.Oid && k.Type == 'f')
                .Select(k => new CleEtrangereCatalogue(k.Nom, k.Colonnes, k.SchemaCible!, k.TableCible!, k.Cibles, Suppression(k.Suppression)))],
            [.. unicites.Where(u => u.Oid == t.Oid).Select(u => u.Unicite)],
            [.. contraintes.Where(k => k.Oid == t.Oid && k.Type == 'c').Select(k => k.Definition)]))];
    }

    private static string Suppression(char code) => code switch
    {
        'c' => "CASCADE",
        'r' => "RESTRICT",
        'n' => "SET NULL",
        'd' => "SET DEFAULT",
        _ => "NO ACTION",
    };

    private static async Task LireAsync(NpgsqlConnection connexion, string[] exclus, string sql, Action<NpgsqlDataReader> ligne, CancellationToken ct)
    {
        await using var commande = new NpgsqlCommand(sql, connexion);
        commande.Parameters.AddWithValue("exclus", exclus);
        await using var lecteur = await commande.ExecuteReaderAsync(ct);
        while (await lecteur.ReadAsync(ct))
        {
            ligne(lecteur);
        }
    }
}
