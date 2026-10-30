using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Modelisation;

namespace Gprojet.Backend.Services.Modelisation;

/// <summary>
/// Transformation MCD → MLD (03-mcd.md §8), composant pur et déterministe : seule source de la dérivation des noms, partagée par le
/// contrôle de cohérence (<see cref="ControleCoherence"/>), la génération persistée du MLD et le générateur P11. Entrée : le modèle chargé en entier
/// (modules → entités → attributs, modules → énumérations → valeurs, associations → pattes et attributs).
/// <list type="bullet">
/// <item>R1 — entité ENTITE / REFERENTIEL : table <c>module.schema_bd . entite.nom_technique</c>, PK <c>id uuid DEFAULT uuidv7()</c> (un attribut identifiant UUID
/// nommé <c>id</c> en devient la source), colonnes d'audit / de suppression logique selon les options ; la concurrence est la colonne système <c>xmin</c>
/// (aucune colonne MLD) ; un identifiant autre que <c>id</c> est NOT NULL + UNIQUE ; un attribut calculé n'a pas de colonne.</item>
/// <item>R2 — binaire (x,1)—(x,n) : FK <c>(rôle de la patte référencée ?? nom technique de l'entité référencée)_id</c> côté patte max 1, NOT NULL si son min = 1.</item>
/// <item>R3 — (x,n)—(x,n) : table d'association, une FK NOT NULL par patte, PK <c>id</c> + UNIQUE (fk1, fk2).</item>
/// <item>R4 — association porteuse d'attributs : table d'association, toujours.</item>
/// <item>R5 — deux pattes max 1 : FK côté min 1 (sinon côté 2e patte) + UNIQUE.</item>
/// <item>R6 — n-aire (≥ 3 pattes) : table d'association à n FK. Une table d'association est créée dans le schéma de l'entité de la 1re patte, nommée
/// <c>association.nom_technique</c>, avec id, audit et suppression logique.</item>
/// <item>R7 — réflexive : FK vers la même table, nommée par le rôle (rôle obligatoire, exigé à la saisie).</item>
/// <item>R8 — ON DELETE : composition CASCADE, agrégation SET NULL, simple (et polymorphe) : <c>association.regle_suppression</c> (RESTRICT par défaut) ;
/// SET NULL sur une colonne NOT NULL devient RESTRICT.</item>
/// <item>R9 — attribut ENUM : <c>integer</c> (stockage ENTIER) ou le type texte de la correspondance ENUM, + CHECK IN (valeurs, dans l'ordre).</item>
/// <item>R10 — héritage selon la stratégie de la racine : TPH (défaut) une table racine avec les colonnes des sous-entités (nullables) et une colonne
/// <c>discriminant</c> (CHECK IN des entités concrètes) dès qu'il y a une sous-entité ; TPT une table par entité, la sous-table n'a que <c>id</c> (PK et FK
/// CASCADE vers la table parente), ses attributs et ses FK ; TPC une table par entité concrète avec toutes les colonnes de sa lignée.</item>
/// </list>
/// Une FK vers une entité sans table (VALEUR, INTERFACE, abstraite en TPC) garde sa colonne mais n'a pas de contrainte. Noms de contraintes :
/// <c>fk_table_colonne</c>, <c>ux_table_colonnes</c>, <c>ck_table_colonne</c> (63 caractères au plus). Types physiques : <c>modelisation.correspondance_type</c>
/// (cible POSTGRESQL) ; sans correspondances (contrôle de noms seul), le type logique.
/// </summary>
internal sealed class TransformationMcdMld
{
    private const int LongueurMax = 63;

    private readonly Dictionary<Guid, Module> _modules;
    private readonly List<Entite> _entites;
    private readonly Dictionary<Guid, Entite> _parId;
    private readonly List<Association> _associations;
    private readonly Dictionary<Guid, Enumeration> _enumerations;
    private readonly IReadOnlyDictionary<TypeLogique, string>? _types;
    private readonly IReadOnlySet<Guid> _exclues;
    private readonly Dictionary<Guid, List<(ColonneCalculee Colonne, Association Association, Guid Referencee, bool Unique)>> _fks = [];

    private TransformationMcdMld(ModeleDomaine modele, IReadOnlyDictionary<TypeLogique, string>? types, IReadOnlySet<Guid>? exclues)
    {
        _modules = modele.Modules.ToDictionary(m => m.Id);
        _entites = [.. modele.Modules.OrderBy(m => m.Ordre).ThenBy(m => m.Code, StringComparer.Ordinal).ThenBy(m => m.Id)
            .SelectMany(m => m.Entites.OrderBy(e => e.NomTechnique, StringComparer.Ordinal).ThenBy(e => e.Id))];
        _parId = _entites.ToDictionary(e => e.Id);
        _associations = [.. modele.Associations.OrderBy(a => a.NomTechnique, StringComparer.Ordinal).ThenBy(a => a.Id)];
        _enumerations = modele.Modules.SelectMany(m => m.Enumerations).ToDictionary(e => e.Id);
        _types = types;
        _exclues = exclues ?? new HashSet<Guid>();
    }

    /// <summary>
    /// Tables du MLD : tables d'entités (ordre des modules puis des noms techniques) puis tables d'association (ordre des noms techniques).
    /// <paramref name="exclues"/> : entités ignorées (membres d'un cycle d'héritage, signalés par le contrôle de cohérence) ; une association de moins
    /// de 2 pattes ou dont une patte vise une entité inconnue est ignorée.
    /// </summary>
    public static IReadOnlyList<TableCalculee> Calculer(ModeleDomaine modele, IReadOnlyDictionary<TypeLogique, string>? types = null, IReadOnlySet<Guid>? exclues = null)
    {
        ArgumentNullException.ThrowIfNull(modele);
        var t = new TransformationMcdMld(modele, types, exclues);
        var associations = t.Associations();
        return [.. t.TablesEntites(), .. associations];
    }

    private Entite? Parent(Entite e) => e.EntiteParentId is { } p && _parId.TryGetValue(p, out var parent) ? parent : null;

    /// <summary>L'entité puis ses ancêtres jusqu'à la racine (arrêt sur un élément déjà vu).</summary>
    private List<Entite> Lignee(Entite e)
    {
        var lignee = new List<Entite>();
        for (var c = e; c is not null && !lignee.Contains(c); c = Parent(c))
        {
            lignee.Add(c);
        }

        return lignee;
    }

    private bool ProduitTable(Entite e) => (e.Stereotype is Stereotype.Entite or Stereotype.Referentiel) && !_exclues.Contains(e.Id);

    private StrategieHeritage Strategie(Entite e) => Lignee(e)[^1].StrategieHeritage ?? StrategieHeritage.Tph;

    /// <summary>Entité propriétaire de la table qui porte les lignes de <paramref name="e"/> (R10), null si aucune.</summary>
    private Entite? Proprietaire(Entite e) => !ProduitTable(e) ? null : Strategie(e) switch
    {
        StrategieHeritage.Tph => Lignee(e)[^1] is var racine && ProduitTable(racine) ? racine : null,
        StrategieHeritage.Tpc when e.EstAbstraite => null,
        _ => e,
    };

    private string Schema(Entite e) => _modules.TryGetValue(e.ModuleId, out var m) ? m.SchemaBd : "";

    private string ColonneFk(Patte p) => (p.Role ?? _parId[p.EntiteId].NomTechnique) + "_id";

    /// <summary>R2-R7 : FK des binaires notées sur l'entité porteuse ; tables d'association (R3, R4, R6).</summary>
    private List<TableCalculee> Associations()
    {
        var tables = new List<TableCalculee>();
        foreach (var a in _associations)
        {
            var pattes = a.Pattes.OrderBy(p => p.Ordre).ThenBy(p => p.Id).ToList();
            if (pattes.Count < 2 || pattes.Any(p => !_parId.ContainsKey(p.EntiteId)))
            {
                continue;
            }

            if (pattes.Count > 2 || a.Attributs.Count > 0 || pattes.All(p => p.CardMax == CardinaliteMax.N))
            {
                tables.Add(TableAssociation(a, pattes));
                continue;
            }

            var maxUn = pattes.Where(p => p.CardMax == CardinaliteMax.Un).ToList();
            var porteuse = maxUn.Count == 1 ? maxUn[0] : maxUn.Count(p => p.CardMin == 1) == 1 ? maxUn.Single(p => p.CardMin == 1) : pattes[1];
            var referencee = pattes.Single(p => p != porteuse);
            if (!_fks.TryGetValue(porteuse.EntiteId, out var fks))
            {
                _fks[porteuse.EntiteId] = fks = [];
            }

            fks.Add((new ColonneCalculee(ColonneFk(referencee), "uuid", porteuse.CardMin != 1, false, null, 0, null, referencee.Id),
                a, referencee.EntiteId, maxUn.Count == 2));
        }

        return tables;
    }

    private TableCalculee TableAssociation(Association a, List<Patte> pattes)
    {
        var nom = a.NomTechnique;
        var colonnes = Techniques(avecAudit: true, avecSuppression: true);
        var cles = new List<CleEtrangereCalculee>();
        foreach (var p in pattes)
        {
            var colonne = new ColonneCalculee(ColonneFk(p), "uuid", false, false, null, 0, null, p.Id);
            colonnes.Add(colonne);
            AjouterCle(cles, nom, colonne, _parId[p.EntiteId], SurSuppression(a, nullable: false));
        }

        var contraintes = new List<ContrainteCalculee>();
        if (pattes.Count == 2 && pattes.All(p => p.CardMax == CardinaliteMax.N))
        {
            contraintes.Add(Unique(nom, [.. pattes.Select(ColonneFk)]));
        }

        AjouterAttributs(nom, colonnes, contraintes, a.Attributs, nullable: false);
        return new TableCalculee(Schema(_parId[pattes[0].EntiteId]), nom, null, a.Id, Ordonner(colonnes), cles, contraintes);
    }

    private IEnumerable<TableCalculee> TablesEntites()
    {
        var avecTable = _entites.Where(ProduitTable).ToList();
        foreach (var e in avecTable)
        {
            var lignee = Lignee(e);
            var racine = lignee[^1];
            var strategie = racine.StrategieHeritage ?? StrategieHeritage.Tph;
            if ((strategie == StrategieHeritage.Tph && racine != e) || (strategie == StrategieHeritage.Tpc && e.EstAbstraite))
            {
                continue;
            }

            List<Entite> contributrices = strategie switch
            {
                StrategieHeritage.Tph => [e, .. avecTable.Where(x => x != e && Lignee(x)[^1] == e)],
                StrategieHeritage.Tpc => [.. Enumerable.Reverse(lignee)],
                _ => [e],
            };
            var nom = e.NomTechnique;
            var sousTableTpt = strategie == StrategieHeritage.Tpt && racine != e;
            var idSource = contributrices.SelectMany(x => x.Attributs).FirstOrDefault(EstIdUuid)?.Id;
            List<ColonneCalculee> colonnes = sousTableTpt
                ? [new ColonneCalculee("id", "uuid", false, true, null, 0, idSource, null)]
                : Techniques(e.AvecAudit, e.AvecSuppressionLogique, idSource);
            var cles = new List<CleEtrangereCalculee>();
            var contraintes = new List<ContrainteCalculee>();
            if (strategie == StrategieHeritage.Tph && contributrices.Count > 1)
            {
                colonnes.Add(new ColonneCalculee("discriminant", "varchar(63)", false, false, null, 0, null, null));
                contraintes.Add(Check(nom, "discriminant", contributrices.Where(x => !x.EstAbstraite).Select(x => Litteral(x.NomTechnique))));
            }

            if (sousTableTpt && Parent(e) is { } parent)
            {
                AjouterCle(cles, nom, colonnes[0], parent, RegleSuppression.Cascade);
            }

            foreach (var x in contributrices)
            {
                var nullable = strategie == StrategieHeritage.Tph && x != e;
                AjouterAttributs(nom, colonnes, contraintes, x.Attributs.Where(a => !EstIdUuid(a)), nullable);
                foreach (var (colonne, association, referencee, unique) in _fks.GetValueOrDefault(x.Id) ?? [])
                {
                    var c = nullable ? colonne with { EstNullable = true } : colonne;
                    colonnes.Add(c);
                    AjouterCle(cles, nom, c, _parId[referencee], SurSuppression(association, c.EstNullable));
                    if (unique)
                    {
                        contraintes.Add(Unique(nom, [c.Nom]));
                    }
                }
            }

            yield return new TableCalculee(Schema(e), nom, e.Id, null, Ordonner(colonnes), cles, contraintes);
        }
    }

    private static bool EstIdUuid(Attribut a) => a is { NomTechnique: "id", EstIdentifiant: true, TypeLogique: TypeLogique.Uuid };

    /// <summary>R1 : id, audit et suppression logique.</summary>
    private static List<ColonneCalculee> Techniques(bool avecAudit, bool avecSuppression, Guid? idSource = null)
    {
        var colonnes = new List<ColonneCalculee> { new("id", "uuid", false, true, "uuidv7()", 0, idSource, null) };
        if (avecAudit)
        {
            colonnes.AddRange(
            [
                new("cree_le", "timestamptz", false, false, "now()", 0, null, null),
                new("cree_par", "uuid", true, false, null, 0, null, null),
                new("modifie_le", "timestamptz", true, false, null, 0, null, null),
                new("modifie_par", "uuid", true, false, null, 0, null, null),
            ]);
        }

        if (avecSuppression)
        {
            colonnes.AddRange(
            [
                new("est_supprime", "boolean", false, false, "false", 0, null, null),
                new("supprime_le", "timestamptz", true, false, null, 0, null, null),
                new("supprime_par", "uuid", true, false, null, 0, null, null),
            ]);
        }

        return colonnes;
    }

    /// <summary>Attributs non calculés, dans l'ordre de saisie : colonne (R1), UNIQUE (identifiant ou unique), CHECK d'énumération (R9).</summary>
    private void AjouterAttributs(string table, List<ColonneCalculee> colonnes, List<ContrainteCalculee> contraintes, IEnumerable<Attribut> attributs, bool nullable)
    {
        foreach (var a in attributs.Where(a => !a.EstCalcule).OrderBy(a => a.Ordre).ThenBy(a => a.NomTechnique, StringComparer.Ordinal).ThenBy(a => a.Id))
        {
            colonnes.Add(new ColonneCalculee(a.NomTechnique, TypePhysique(a), nullable || !(a.EstObligatoire || a.EstIdentifiant), false, a.ValeurDefaut, 0, a.Id, null));
            if (a.EstIdentifiant || a.EstUnique)
            {
                contraintes.Add(Unique(table, [a.NomTechnique]));
            }

            if (a.TypeLogique == TypeLogique.Enum && a.EnumerationId is { } id && _enumerations.TryGetValue(id, out var en) && en.ValeurEnumerations.Count > 0)
            {
                var valeurs = en.ValeurEnumerations.OrderBy(v => v.Ordre).ThenBy(v => v.Code, StringComparer.Ordinal);
                contraintes.Add(Check(table, a.NomTechnique, en.Stockage == StockageEnumeration.Entier
                    ? valeurs.Select(v => (v.Valeur ?? v.Ordre).ToString(System.Globalization.CultureInfo.InvariantCulture))
                    : valeurs.Select(v => Litteral(v.Code))));
            }
        }
    }

    private string TypePhysique(Attribut a)
    {
        var logique = a.TypeLogique == TypeLogique.Enum && a.EnumerationId is { } id && _enumerations.TryGetValue(id, out var en)
            && en.Stockage == StockageEnumeration.Entier ? TypeLogique.Entier : a.TypeLogique;
        var modele = _types?.GetValueOrDefault(logique) ?? ValeurEnumSql.VersSql(logique);
        var type = modele.Replace("({longueur})", a.Longueur is { } l ? $"({l})" : "", StringComparison.Ordinal);
        return a.PrecisionNum is { } p
            ? type.Replace("{precision}", $"{p}", StringComparison.Ordinal).Replace("{echelle}", $"{a.Echelle ?? 0}", StringComparison.Ordinal)
            : type.Replace("({precision},{echelle})", "", StringComparison.Ordinal);
    }

    /// <summary>FK vers la colonne id de la table de <paramref name="referencee"/> (aucune contrainte si l'entité n'a pas de table).</summary>
    private void AjouterCle(List<CleEtrangereCalculee> cles, string table, ColonneCalculee colonne, Entite referencee, RegleSuppression onDelete)
    {
        if (Proprietaire(referencee) is { } cible)
        {
            cles.Add(new CleEtrangereCalculee(Nom($"fk_{table}_{colonne.Nom}"), colonne.Nom, cible.Id, Schema(cible), cible.NomTechnique, "id", onDelete, colonne.PatteSourceId));
        }
    }

    /// <summary>R8.</summary>
    private static RegleSuppression SurSuppression(Association a, bool nullable)
    {
        var regle = a.Nature switch
        {
            NatureAssociation.Composition => RegleSuppression.Cascade,
            NatureAssociation.Agregation => RegleSuppression.SetNull,
            _ => a.RegleSuppression,
        };
        return regle == RegleSuppression.SetNull && !nullable ? RegleSuppression.Restrict : regle;
    }

    private static ContrainteCalculee Unique(string table, string[] colonnes) =>
        new(Nom($"ux_{table}_{string.Join('_', colonnes)}"), TypeContrainte.Unique, colonnes, null);

    private static ContrainteCalculee Check(string table, string colonne, IEnumerable<string> valeurs) =>
        new(Nom($"ck_{table}_{colonne}"), TypeContrainte.Check, [colonne], $"{colonne} IN ({string.Join(", ", valeurs)})");

    private static string Litteral(string valeur) => $"'{valeur.Replace("'", "''", StringComparison.Ordinal)}'";

    // shortcut: troncature simple à 63 (limite PostgreSQL), deux noms longs peuvent se confondre ; à hacher si un modèle réel le rencontre.
    private static string Nom(string nom) => nom.Length <= LongueurMax ? nom : nom[..LongueurMax];

    private static List<ColonneCalculee> Ordonner(List<ColonneCalculee> colonnes) => [.. colonnes.Select((c, i) => c with { Ordre = (short)(i + 1) })];
}
