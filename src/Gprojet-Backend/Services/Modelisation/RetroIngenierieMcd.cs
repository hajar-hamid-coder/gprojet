using System.Globalization;
using System.Text.RegularExpressions;
using Gprojet.Backend.Common.Modelisation;
using Gprojet.Backend.Entities.Modelisation;

namespace Gprojet.Backend.Services.Modelisation;

/// <summary>
/// Rétro-ingénierie (P10-T05), composant pur : tables lues dans le catalogue d'une base PostgreSQL (MLD) → modèle MCD en mémoire, que l'export
/// (<c>EchangeModeleMapper</c>) rend importable par le chemin d'import. Règles, choisies pour que la transformation MCD → MLD
/// (<see cref="TransformationMcdMld"/>) redonne les mêmes tables et les mêmes noms de colonnes de FK :
/// <list type="bullet">
/// <item>Un schéma = un module (code = schéma en majuscules).</item>
/// <item>Table d'association N:N : exactement 2 clés étrangères mono-colonne NOT NULL (et aucune autre), table référencée par aucune FK, et soit aucune autre
/// colonne métier (association pure), soit une unicité exactement sur ces 2 colonnes (association porteuse : les autres colonnes deviennent ses attributs).
/// Pattes (0,N), nommées par le rôle <c>colonne sans _id</c> (omis s'il vaut le nom de l'entité, toujours présent si réflexive).</item>
/// <item>Toute autre table = entité : <c>id</c> (clé primaire) devient l'identifiant UUID <c>id</c>, les colonnes d'audit / de suppression logique
/// deviennent les options (si le groupe est complet), chaque colonne restante un attribut (type logique, longueur, précision, NOT NULL, défaut
/// de la liste blanche, unicité, colonne générée = calculé) ; un CHECK <c>col IN ('A', 'B')</c> devient une énumération (stockage TEXTE).</item>
/// <item>Clé étrangère mono-colonne d'une entité = association binaire : patte référencée (0,N) — (0,1) si la colonne est unique — de rôle
/// <c>colonne sans _id</c> s'il diffère du nom de l'entité référencée ; patte porteuse (1,1) si NOT NULL, sinon (0,1). FK réflexive : rôles sur les deux
/// pattes. ON DELETE CASCADE / SET NULL / autre → règle de suppression CASCADE / SET_NULL / RESTRICT.</item>
/// <item>Unicité multi-colonnes sur des attributs = index unique ; attribut libellé = premier attribut nommé libelle, nom, intitule, titre, code ou numero.</item>
/// </list>
/// Non repris (pertes assumées) : FK composites ou vers une table hors catalogue (colonnes gardées en attributs), CHECK autres que d'énumération,
/// index non uniques, héritage (aucune table n'est reconnue comme sous-table), type d'une clé primaire <c>id</c> non UUID (devient UUID).
/// </summary>
internal static partial class RetroIngenierieMcd
{
    private const int LongueurMax = 63;
    private static readonly string[] Audit = ["cree_le", "cree_par", "modifie_le", "modifie_par"];
    private static readonly string[] Suppression = ["est_supprime", "supprime_le", "supprime_par"];
    private static readonly string[] Libelles = ["libelle", "nom", "intitule", "titre", "code", "numero"];
    private static readonly HashSet<string> Techniques = ["id", .. Audit, .. Suppression];

    public static ModeleDomaine Transformer(IEnumerable<TableCatalogue> catalogue, string nom, string namespaceRacine)
    {
        ArgumentNullException.ThrowIfNull(catalogue);
        var tables = catalogue.OrderBy(t => t.Schema, StringComparer.Ordinal).ThenBy(t => t.Nom, StringComparer.Ordinal).ToList();
        var connues = tables.Select(t => (t.Schema, t.Nom)).ToHashSet();
        var referencees = tables.SelectMany(t => t.ClesEtrangeres).Select(k => (k.SchemaCible, k.TableCible)).ToHashSet();
        List<CleEtrangereCatalogue> Simples(TableCatalogue t) =>
            [.. t.ClesEtrangeres.Where(k => k.Colonnes.Count == 1 && k.ColonnesCibles.Count == 1 && connues.Contains((k.SchemaCible, k.TableCible)))];

        var modele = new ModeleDomaine { Nom = nom, NamespaceRacine = namespaceRacine };
        var modules = new Dictionary<string, Module>(StringComparer.Ordinal);
        foreach (var schema in tables.Select(t => t.Schema).Distinct())
        {
            var module = new Module
            {
                ModeleId = modele.Id, Code = Tronquer(schema.ToUpperInvariant(), 50), Nom = schema, SchemaBd = schema,
                Namespace = $"{namespaceRacine}.{Pascal(schema)}", Ordre = (short)(modules.Count + 1),
            };
            modules[schema] = module;
            modele.Modules.Add(module);
        }

        var associations = tables.Where(t => EstAssociation(t, Simples(t), referencees)).ToHashSet();
        var nomsAssociations = associations.Select(t => t.Nom).ToHashSet(StringComparer.Ordinal);
        var entites = new Dictionary<(string, string), Entite>();
        foreach (var t in tables.Where(t => !associations.Contains(t)))
        {
            entites[(t.Schema, t.Nom)] = Entite(t, modules[t.Schema], [.. Simples(t).Select(k => k.Colonnes[0])]);
        }

        foreach (var t in tables)
        {
            if (associations.Contains(t))
            {
                modele.Associations.Add(TableAssociation(modele, t, Simples(t), modules[t.Schema], entites));
                continue;
            }

            foreach (var k in Simples(t).Where(k => !t.ClePrimaire.Contains(k.Colonnes[0])))
            {
                modele.Associations.Add(Binaire(modele, t, k, entites, nomsAssociations));
            }
        }

        return modele;
    }

    private static bool EstAssociation(TableCatalogue t, List<CleEtrangereCatalogue> simples, HashSet<(string, string)> referencees)
    {
        if (simples.Count != 2 || t.ClesEtrangeres.Count != 2 || referencees.Contains((t.Schema, t.Nom)))
        {
            return false;
        }

        var fk = simples.Select(k => k.Colonnes[0]).ToHashSet(StringComparer.Ordinal);
        if (fk.Count != 2 || t.Colonnes.Any(c => fk.Contains(c.Nom) && c.EstNullable))
        {
            return false;
        }

        return !t.Colonnes.Any(c => !fk.Contains(c.Nom) && !Techniques.Contains(c.Nom))
               || t.Unicites.Select(u => u.Colonnes).Append(t.ClePrimaire).Any(u => u.Count == 2 && fk.SetEquals(u));
    }

    private static Entite Entite(TableCatalogue t, Module module, HashSet<string> colonnesFk)
    {
        var avecAudit = Audit.All(a => t.Colonnes.Any(c => c.Nom == a));
        var avecSuppression = Suppression.All(a => t.Colonnes.Any(c => c.Nom == a));
        var e = new Entite
        {
            ModuleId = module.Id, Nom = t.Nom, NomTechnique = t.Nom, NomPluriel = t.Nom + "s",
            AvecAudit = avecAudit, AvecSuppressionLogique = avecSuppression,
        };
        var idTechnique = t.ClePrimaire is ["id"];
        short ordre = 1;
        foreach (var c in t.Colonnes)
        {
            if (idTechnique && c.Nom == "id")
            {
                e.Attributs.Add(new Attribut { EntiteId = e.Id, Nom = "id", NomTechnique = "id", TypeLogique = TypeLogique.Uuid, EstIdentifiant = true, Ordre = ordre++ });
                continue;
            }

            if (colonnesFk.Contains(c.Nom) || (avecAudit && Audit.Contains(c.Nom)) || (avecSuppression && Suppression.Contains(c.Nom)))
            {
                continue;
            }

            var a = Attribut(t, c, module, ordre++);
            a.EntiteId = e.Id;
            a.EstIdentifiant = !idTechnique && t.ClePrimaire.Contains(c.Nom);
            e.Attributs.Add(a);
        }

        var parNom = e.Attributs.ToDictionary(a => a.NomTechnique, StringComparer.Ordinal);
        foreach (var u in t.Unicites.Where(u => u.Colonnes.Count > 1 && u.Colonnes.All(parNom.ContainsKey)))
        {
            var index = new IndexEntite { EntiteId = e.Id, Nom = u.Nom, EstUnique = true };
            short rang = 1;
            foreach (var colonne in u.Colonnes)
            {
                index.IndexAttributs.Add(new IndexAttribut { IndexId = index.Id, AttributId = parNom[colonne].Id, Ordre = rang++ });
            }

            e.IndexEntites.Add(index);
        }

        e.AttributLibelleId = Libelles.Select(parNom.GetValueOrDefault).FirstOrDefault(a => a is { EstCalcule: false })?.Id;
        module.Entites.Add(e);
        return e;
    }

    private static Attribut Attribut(TableCatalogue t, ColonneCatalogue c, Module module, short ordre)
    {
        var (type, longueur, precision, echelle) = Type(c.Type);
        var a = new Attribut
        {
            Nom = c.Nom, NomTechnique = c.Nom, TypeLogique = type, Longueur = longueur, PrecisionNum = precision, Echelle = echelle,
            EstObligatoire = !c.EstNullable, EstCalcule = c.EstGeneree, ValeurDefaut = c.EstGeneree ? null : Defaut(c.Defaut), Ordre = ordre,
            EstUnique = t.Unicites.Any(u => u.Colonnes.Count == 1 && u.Colonnes[0] == c.Nom),
        };
        if (type is TypeLogique.Texte or TypeLogique.TexteLong && ValeursEnumeration(t, c.Nom) is { } valeurs)
        {
            var enumeration = new Enumeration { ModuleId = module.Id, NomTechnique = Unique(module.Enumerations.Select(x => x.NomTechnique), $"{t.Nom}_{c.Nom}") };
            enumeration.Nom = enumeration.NomTechnique;
            for (var i = 0; i < valeurs.Count; i++)
            {
                enumeration.ValeurEnumerations.Add(new ValeurEnumeration { EnumerationId = enumeration.Id, Code = valeurs[i], Libelle = valeurs[i], Ordre = (short)(i + 1) });
            }

            module.Enumerations.Add(enumeration);
            (a.TypeLogique, a.Longueur, a.EnumerationId) = (TypeLogique.Enum, null, enumeration.Id);
        }

        return a;
    }

    /// <summary>Valeurs du CHECK d'énumération de la colonne (forme normalisée par <c>pg_get_constraintdef</c>), null s'il n'y en a pas.</summary>
    private static List<string>? ValeursEnumeration(TableCatalogue t, string colonne)
    {
        foreach (var check in t.Checks)
        {
            var m = CheckVarchar().Match(check) is { Success: true } v ? v : CheckTexte().Match(check);
            if (m.Success && m.Groups["col"].Value == colonne && ListeLitteraux().IsMatch(m.Groups["vals"].Value))
            {
                var valeurs = Litteral().Matches(m.Groups["vals"].Value).Select(x => x.Groups[1].Value.Replace("''", "'", StringComparison.Ordinal)).ToList();
                if (valeurs.Count > 0 && valeurs.All(x => x.Length is > 0 and <= 50) && valeurs.Distinct(StringComparer.Ordinal).Count() == valeurs.Count)
                {
                    return valeurs;
                }
            }
        }

        return null;
    }

    private static Association TableAssociation(ModeleDomaine modele, TableCatalogue t, List<CleEtrangereCatalogue> fks, Module module,
        Dictionary<(string, string), Entite> entites)
    {
        var a = new Association { ModeleId = modele.Id, Nom = t.Nom, NomTechnique = t.Nom, RegleSuppression = Regle(fks[0].SurSuppression) };
        // La table d'association dérivée va dans le schéma de l'entité de la 1re patte : une patte vers son propre schéma passe en tête.
        var ordonnees = fks.OrderBy(k => k.SchemaCible == t.Schema ? 0 : 1).ThenBy(k => t.Colonnes.ToList().FindIndex(c => c.Nom == k.Colonnes[0])).ToList();
        var reflexive = ordonnees[0].TableCible == ordonnees[1].TableCible && ordonnees[0].SchemaCible == ordonnees[1].SchemaCible;
        short ordre = 1;
        foreach (var k in ordonnees)
        {
            var cible = entites[(k.SchemaCible, k.TableCible)];
            var role = Base(k.Colonnes[0]);
            a.Pattes.Add(new Patte
            {
                AssociationId = a.Id, EntiteId = cible.Id, CardMin = 0, CardMax = CardinaliteMax.N, Role = reflexive || role != cible.NomTechnique ? role : null, Ordre = ordre++,
            });
        }

        var fk = fks.Select(k => k.Colonnes[0]).ToHashSet(StringComparer.Ordinal);
        short rang = 1;
        foreach (var c in t.Colonnes.Where(c => !fk.Contains(c.Nom) && !Techniques.Contains(c.Nom)))
        {
            var attribut = Attribut(t, c, module, rang++);
            attribut.AssociationId = a.Id;
            a.Attributs.Add(attribut);
        }

        return a;
    }

    private static Association Binaire(ModeleDomaine modele, TableCatalogue t, CleEtrangereCatalogue k, Dictionary<(string, string), Entite> entites, HashSet<string> noms)
    {
        var colonne = k.Colonnes[0];
        var porteuse = entites[(t.Schema, t.Nom)];
        var referencee = entites[(k.SchemaCible, k.TableCible)];
        var reflexive = porteuse == referencee;
        var role = Base(colonne);
        var nom = Unique(noms, $"fk_{t.Nom}_{role}");
        noms.Add(nom);
        var a = new Association { ModeleId = modele.Id, Nom = nom, NomTechnique = nom, RegleSuppression = Regle(k.SurSuppression) };
        var unique = t.Unicites.Any(u => u.Colonnes.Count == 1 && u.Colonnes[0] == colonne);
        var nullable = t.Colonnes.First(c => c.Nom == colonne).EstNullable;
        // Patte référencée en 1re : en (0,1)—(0,1), la transformation porte la FK sur la 2e patte.
        a.Pattes.Add(new Patte
        {
            AssociationId = a.Id, EntiteId = referencee.Id, CardMin = 0, CardMax = unique ? CardinaliteMax.Un : CardinaliteMax.N,
            Role = reflexive || role != referencee.NomTechnique ? role : null, Ordre = 1,
        });
        a.Pattes.Add(new Patte
        {
            AssociationId = a.Id, EntiteId = porteuse.Id, CardMin = (short)(nullable ? 0 : 1), CardMax = CardinaliteMax.Un,
            Role = reflexive ? Tronquer(t.Nom == role ? t.Nom + "_source" : t.Nom) : null, Ordre = 2,
        });
        return a;
    }

    private static RegleSuppression Regle(string surSuppression) => surSuppression switch
    {
        "CASCADE" => RegleSuppression.Cascade,
        "SET NULL" => RegleSuppression.SetNull,
        _ => RegleSuppression.Restrict,
    };

    /// <summary>Type logique d'un type PostgreSQL (<c>format_type</c>) ; inconnu (ltree, inet, time…) : TEXTE_LONG ; tableau : JSON.</summary>
    internal static (TypeLogique Type, int? Longueur, short? Precision, short? Echelle) Type(string type)
    {
        if (type.EndsWith("[]", StringComparison.Ordinal))
        {
            return (TypeLogique.Json, null, null, null);
        }

        if (type.StartsWith("timestamp", StringComparison.Ordinal))
        {
            return (TypeLogique.DateHeure, null, null, null);
        }

        var m = TypeParametre().Match(type);
        int? p = m.Groups["p"].Success ? int.Parse(m.Groups["p"].Value, CultureInfo.InvariantCulture) : null;
        int? s = m.Groups["s"].Success ? int.Parse(m.Groups["s"].Value, CultureInfo.InvariantCulture) : null;
        return (m.Success ? m.Groups["base"].Value : type) switch
        {
            "character varying" or "character" or "bpchar" => (TypeLogique.Texte, p, null, null),
            "text" => (TypeLogique.TexteLong, null, null, null),
            "smallint" or "integer" or "bigint" => (TypeLogique.Entier, null, null, null),
            "numeric" when p is not null => (TypeLogique.Decimal, null, (short)Math.Min(p.Value, 38), (short)Math.Min(s ?? 0, Math.Min(p.Value, 38))),
            "numeric" or "real" or "double precision" => (TypeLogique.Decimal, null, 38, 10),
            "boolean" => (TypeLogique.Booleen, null, null, null),
            "date" => (TypeLogique.Date, null, null, null),
            "uuid" => (TypeLogique.Uuid, null, null, null),
            "json" or "jsonb" => (TypeLogique.Json, null, null, null),
            "bytea" => (TypeLogique.Fichier, null, null, null),
            _ => (TypeLogique.TexteLong, null, null, null),
        };
    }

    /// <summary>Défaut repris s'il entre dans la liste blanche du MPD, après retrait du transtypage d'un littéral (<c>'X'::character varying</c> → <c>'X'</c>).</summary>
    internal static string? Defaut(string? expression)
    {
        if (expression is null)
        {
            return null;
        }

        var valeur = DefautTranstype().Match(expression) is { Success: true } m ? m.Groups["v"].Value : expression;
        return DefautValide().IsMatch(valeur) ? valeur : null;
    }

    private static string Base(string colonne) => colonne.EndsWith("_id", StringComparison.Ordinal) && colonne.Length > 3 ? colonne[..^3] : colonne;

    private static string Pascal(string snake) =>
        string.Concat(snake.Split('_', StringSplitOptions.RemoveEmptyEntries).Select(p => char.ToUpperInvariant(p[0]) + p[1..]));

    private static string Tronquer(string nom, int max = LongueurMax) => nom.Length <= max ? nom : nom[..max];

    /// <summary>Nom (tronqué à 63) absent de <paramref name="pris"/>, suffixé _2, _3… au besoin.</summary>
    private static string Unique(IEnumerable<string> pris, string nom)
    {
        var existants = pris.ToHashSet(StringComparer.Ordinal);
        var candidat = Tronquer(nom);
        for (var i = 2; existants.Contains(candidat); i++)
        {
            candidat = Tronquer(nom, LongueurMax - $"_{i}".Length) + $"_{i}";
        }

        return candidat;
    }

    [GeneratedRegex(@"^(?<base>[a-z ]+?)(\((?<p>[0-9]+)(,(?<s>[0-9]+))?\))?\z")]
    private static partial Regex TypeParametre();

    [GeneratedRegex(@"^CHECK \(\(\((?<col>[a-z_][a-z0-9_]*)\)::text = ANY \(\(ARRAY\[(?<vals>.*)\]\)::text\[\]\)\)\)\z")]
    private static partial Regex CheckVarchar();

    [GeneratedRegex(@"^CHECK \(\((?<col>[a-z_][a-z0-9_]*) = ANY \(ARRAY\[(?<vals>.*)\]\)\)\)\z")]
    private static partial Regex CheckTexte();

    [GeneratedRegex(@"^'(?:[^']|'')*'::[a-z ]+(?:, '(?:[^']|'')*'::[a-z ]+)*\z")]
    private static partial Regex ListeLitteraux();

    [GeneratedRegex(@"'((?:[^']|'')*)'::")]
    private static partial Regex Litteral();

    [GeneratedRegex(@"^(?:\((?<v>-?[0-9]+(?:\.[0-9]+)?)\)::[a-z ]+|(?<v>'(?:[^']|'')*')::(?:character varying|text|bpchar|character))\z")]
    private static partial Regex DefautTranstype();

    [GeneratedRegex(GenerateurMpdPostgres.MotifDefaut, RegexOptions.IgnoreCase)]
    private static partial Regex DefautValide();
}
