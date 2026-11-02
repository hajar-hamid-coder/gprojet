using Npgsql;

namespace Gprojet.Backend.Tests.Integration;

/// <summary>
/// Portage C# de la comparaison de <c>scripts/comparer-schema.py</c> (mêmes requêtes pg_catalog, même exclusion, même format d'écart), pour les
/// tests qui tournent aussi en CI (serveur fourni, sans psql ni Python). Le script reste la référence : toute requête modifiée là doit l'être ici.
/// </summary>
internal static class ComparateurSchema
{
    private const string Exclusion = "__EFMigrationsHistory";
    private const string Ns = "n.nspname NOT IN ('pg_catalog','information_schema','pg_toast') AND n.nspname NOT LIKE 'pg_temp%' AND n.nspname <> 'quartz'";
    private static string HorsExt(string oid) => $"NOT EXISTS (SELECT 1 FROM pg_depend d WHERE d.objid = {oid} AND d.deptype = 'e')";
    private static readonly string Rel = $"{Ns} AND c.relname <> '{Exclusion}' AND " + HorsExt("c.oid");

    private static readonly (string Categorie, string Requete)[] Requetes =
    [
        ("schéma", $"SELECT n.nspname FROM pg_namespace n WHERE {Ns} AND n.nspname NOT LIKE 'pg_toast%'"),
        ("extension", "SELECT e.extname || ' @' || n.nspname FROM pg_extension e JOIN pg_namespace n ON n.oid = e.extnamespace"),
        ("relation", $"""
            SELECT n.nspname||'.'||c.relname, c.relkind, c.relpersistence FROM pg_class c
            JOIN pg_namespace n ON n.oid = c.relnamespace WHERE {Rel} AND c.relkind IN ('r','p','v','m','S','f')
            """),
        ("colonne", $"""
            SELECT n.nspname||'.'||c.relname||'.'||a.attname, format_type(a.atttypid, a.atttypmod),
                   CASE WHEN a.attnotnull THEN 'NOT NULL' ELSE 'NULL' END,
                   coalesce(pg_get_expr(ad.adbin, ad.adrelid), '<sans defaut>'), a.attidentity, a.attgenerated,
                   coalesce(co.collname, '')
            FROM pg_attribute a JOIN pg_class c ON c.oid = a.attrelid JOIN pg_namespace n ON n.oid = c.relnamespace
            LEFT JOIN pg_attrdef ad ON ad.adrelid = a.attrelid AND ad.adnum = a.attnum
            LEFT JOIN pg_collation co ON co.oid = a.attcollation AND a.attcollation <> 100
            WHERE {Rel} AND c.relkind IN ('r','p','v','m','f') AND a.attnum > 0 AND NOT a.attisdropped
            """),
        ("contrainte", $"""
            SELECT n.nspname||'.'||c.relname||' '||k.conname, k.contype, pg_get_constraintdef(k.oid), k.condeferrable, k.condeferred
            FROM pg_constraint k JOIN pg_class c ON c.oid = k.conrelid JOIN pg_namespace n ON n.oid = c.relnamespace
            WHERE {Rel}
            """),
        ("index", $"""
            SELECT n.nspname||'.'||i.relname, pg_get_indexdef(i.oid)
            FROM pg_index x JOIN pg_class i ON i.oid = x.indexrelid JOIN pg_class c ON c.oid = x.indrelid
            JOIN pg_namespace n ON n.oid = i.relnamespace WHERE {Rel}
            """),
        ("trigger", $"""
            SELECT n.nspname||'.'||c.relname||' '||t.tgname, pg_get_triggerdef(t.oid), t.tgenabled
            FROM pg_trigger t JOIN pg_class c ON c.oid = t.tgrelid JOIN pg_namespace n ON n.oid = c.relnamespace
            WHERE {Rel} AND NOT t.tgisinternal
            """),
        ("fonction", $"""
            SELECT n.nspname||'.'||p.proname||'('||pg_get_function_identity_arguments(p.oid)||')',
                   regexp_replace(pg_get_functiondef(p.oid), '\s+', ' ', 'g')
            FROM pg_proc p JOIN pg_namespace n ON n.oid = p.pronamespace
            WHERE {Ns} AND {HorsExt("p.oid")}
            """),
        ("lignes", $"""
            SELECT n.nspname||'.'||c.relname,
                   (xpath('/row/n/text()', query_to_xml(format('SELECT count(*) AS n FROM %I.%I', n.nspname, c.relname), false, true, '')))[1]::text
            FROM pg_class c JOIN pg_namespace n ON n.oid = c.relnamespace WHERE {Rel} AND c.relkind IN ('r','p')
            """),
    ];

    /// <summary>Écarts au format du script (<c>--gauche</c> / <c>--droite</c>), triés par catégorie puis clé (ordinal).</summary>
    public static async Task<List<string>> ComparerAsync(NpgsqlConnection gauche, NpgsqlConnection droite, string nomGauche, string nomDroite)
    {
        var largeur = Math.Max(nomGauche.Length, nomDroite.Length);
        var ecarts = new List<string>();
        foreach (var (categorie, requete) in Requetes)
        {
            var a = await PhotoAsync(gauche, requete);
            var b = await PhotoAsync(droite, requete);
            foreach (var cle in a.Keys.Union(b.Keys).Order(StringComparer.Ordinal))
            {
                if (!b.TryGetValue(cle, out var vb))
                {
                    ecarts.Add($"[{categorie}] {cle} : seulement dans {nomGauche} ({a[cle]})");
                }
                else if (!a.TryGetValue(cle, out var va))
                {
                    ecarts.Add($"[{categorie}] {cle} : seulement dans {nomDroite} ({vb})");
                }
                else if (va != vb)
                {
                    ecarts.Add($"[{categorie}] {cle} :\n    {nomGauche.PadRight(largeur)} : {va}\n    {nomDroite.PadRight(largeur)} : {vb}");
                }
            }
        }

        return ecarts;
    }

    /// <summary>Clé (1re colonne) → autres colonnes jointes par « | », rendues comme psql (booléens t/f, NULL vide).</summary>
    private static async Task<Dictionary<string, string>> PhotoAsync(NpgsqlConnection c, string requete)
    {
        var photo = new Dictionary<string, string>(StringComparer.Ordinal);
        await using var commande = new NpgsqlCommand(requete, c);
        await using var lecteur = await commande.ExecuteReaderAsync();
        while (await lecteur.ReadAsync())
        {
            var valeurs = Enumerable.Range(0, lecteur.FieldCount).Select(i => lecteur.IsDBNull(i) ? "" : lecteur.GetValue(i) switch
            {
                bool v => v ? "t" : "f",
                char v => v == '\0' ? "" : v.ToString(),
                var v => Convert.ToString(v, System.Globalization.CultureInfo.InvariantCulture) ?? "",
            }).ToList();
            photo[valeurs[0]] = string.Join(" | ", valeurs.Skip(1));
        }

        return photo;
    }
}
