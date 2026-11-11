using System.Collections.Frozen;
using System.Globalization;
using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Conception;
using Gprojet.Backend.Entities.Modelisation;
using Gprojet.Backend.Services.Conception;
using Gprojet.Backend.Services.Modelisation;
using Scriban.Runtime;

namespace Gprojet.Backend.Services.Generation;

/// <summary>
/// Modèle de rendu des templates, construit une fois par génération en LECTURE du modèle (aucune écriture : pas de restriction de statut).
/// Il n'expose que des <see cref="ScriptObject"/> / <see cref="ScriptArray"/> de valeurs simples (chaînes, booléens, entiers), figés en lecture
/// seule : aucun objet .NET n'est atteignable par réflexion depuis un template. Clés en snake_case, valeurs d'énumérations au format SQL
/// (<c>ENTITE</c>, <c>DOTNET_10</c>, cardinalités <c>1</c> / <c>N</c>). Noms de tables et de colonnes : <see cref="TransformationMcdMld"/> (source unique).
/// <list type="bullet">
/// <item><c>modele</c> : nom, version, statut, namespace_racine, sgbd, description, modules, entites, enumerations, associations ; cible backend (P11-T02) :
/// namespace_backend (<c>{namespace_racine}.Backend</c>), dossier_backend (<c>src/{namespace_racine}-Backend</c>), contexte (classe du DbContext) ;
/// socle (P11-T03) : projet_backend (<c>{namespace_racine}-Backend</c>, nom du .csproj et de l'assembly), prefixe (PascalCase de namespace_racine :
/// méthodes <c>Add{prefixe}…</c>), schema_sql (script DDL PostgreSQL du MLD, <see cref="GenerateurMpdPostgres"/>) ; front (P11-T04) : namespace_front
/// (<c>{namespace_racine}.Front</c>, espace de noms racine), dossier_front (<c>src/{namespace_racine}-Front</c>), projet_front (<c>{namespace_racine}-Front</c>,
/// nom du .csproj et de l'assembly ; tests : <c>{projet_front}.Tests</c>).</item>
/// <item><c>config</c> : stack_back, stack_front, architecture, depot_gitlab_id, branche_cible (valeurs par défaut sans configuration).</item>
/// <item><c>module</c> : code, nom, schema, namespace, ordre, entites, enumerations.</item>
/// <item><c>enumeration</c> (portée par énumération, sinon null) : nom, nom_technique, classe, stockage, description, module, module_namespace,
/// valeurs {code, membre (PascalCase du code, préfixé de Valeur s'il ne commence pas par une lettre), libelle, valeur, valeur_entier (valeur ?? ordre, stockage ENTIER), ordre}.</item>
/// <item><c>entite</c> : classe (PascalCase du nom technique), nom, nom_technique, nom_pluriel, libelle, description, stereotype, est_abstraite,
/// strategie_heritage, parent (classe), options (est_racine_agregat, avec_audit, avec_suppression_logique, avec_concurrence, generer_api, generer_pages),
/// module {code, nom, schema, namespace}, table {schema, nom}, dto {lecture, creation, modification, liste}, attribut_libelle, attributs, navigations ;
/// pour les templates de couches (P11-T02) : table_propre (la table de l'entité est la sienne : ToTable), strategie (TPH, TPT ou TPC de la racine),
/// est_racine_hierarchie, concretes_tph [{classe, valeur}] (discriminant de la racine TPH, vide sans sous-entité), audit_effectif,
/// suppression_effective, concurrence_effective (options de la racine de la hiérarchie), jeton (propriété du jeton de concurrence des DTO :
/// Version, ou VersionLigne si la lignée a un attribut Version), attributs_lignee et navigations_lignee (ancêtres puis
/// entité : DTO), namespaces_lies (namespaces des autres modules référencés par énumération ou navigation, triés), uniques [{nom, proprietes}]
/// et checks [{nom, expression}] (contraintes du MLD), index [{nom, est_unique, proprietes}] (index du modèle) ; fiche écran (P14-T05) : <c>ecran</c>
/// (null sans écran lié à l'entité) {numero, nom, type, statut, champs [{ordre, libelle, nom_technique, propriete (attribut lié, sinon null), composant,
/// est_obligatoire (contrainte effective, héritée de l'attribut), obligatoire_herite, longueur, regle_validation, source}], actions [{ordre, libelle,
/// type, endpoint_api, message, ecran_cible (numéro)}]}.</item>
/// <item><c>attribut</c> : nom, nom_technique, propriete, libelle, type_logique, type_cs (suffixe <c>?</c> si non obligatoire), type_cs_base, type_sql,
/// colonne, colonne_nullable, est_nullable, longueur, precision, echelle, est_identifiant, est_obligatoire, est_unique, est_calcule, valeur_defaut,
/// visibilite, regex, valeur_min, valeur_max, controle_ui, afficher_dans_liste, est_filtrable, est_triable, ordre, enumeration (classe),
/// enumeration_namespace, enumeration_stockage, est_cle (source de la colonne <c>id</c>), est_valeur (type C# valeur), valeur_min_cs / valeur_max_cs
/// (littéral C# si le type est numérique et la borne un nombre, sinon null).</item>
/// <item><c>navigation</c> (de l'entité vers l'autre patte d'une de ses associations) : nom (unique dans l'entité), cible (classe), cible_nom_technique, cible_module,
/// est_collection et est_obligatoire (cardinalités MERISE de la patte de l'entité), card_min, card_max, cible_card_min, cible_card_max,
/// est_navigable, role, association, nature, regle_suppression, colonne_fk (FK portée par la table de l'entité), table_association {schema, nom} ;
/// pour les templates de couches (P11-T02) : type (REFERENCE : FK portée par l'entité ; INVERSE : FK portée par la cible ; N_N : binaire (x,N)—(x,N)
/// sans attribut ; AUTRE : table d'association n-aire ou porteuse, non mappée), cible_namespace, cible_libelle (propriété libellé de la cible),
/// inverse (nom de la navigation réciproque, null si elle n'est pas navigable), inverse_est_collection, propriete_fk, fk_nullable, type_fk, contrainte_fk,
/// on_delete (membre de DeleteBehavior), configurer (N_N : le côté qui configure la table), colonne_source / colonne_cible, propriete_source /
/// propriete_cible, contrainte_source / contrainte_cible, on_delete_source / on_delete_cible, unique (N_N).</item>
/// </list>
/// </summary>
internal sealed class ModeleRendu
{
    private ModeleRendu(ScriptObject modele, ScriptObject config, List<(string Element, ScriptObject Module, List<(string Element, ScriptObject Entite)> Entites)> modules)
    {
        Modele = modele;
        Config = config;
        Modules = modules;
    }

    public ScriptObject Modele { get; }

    public ScriptObject Config { get; }

    /// <summary>Modules (ordre, code, id) et leurs entités (nom technique, id), avec le libellé d'élément des erreurs.</summary>
    public IReadOnlyList<(string Element, ScriptObject Module, List<(string Element, ScriptObject Entite)> Entites)> Modules { get; }

    public static ModeleRendu Construire(ModeleDomaine modele, CorrespondancesTypes types, ConfigGeneration? config, IReadOnlyList<Ecran>? ecrans = null)
    {
        ArgumentNullException.ThrowIfNull(modele);
        ArgumentNullException.ThrowIfNull(types);
        var c = new Construction(modele, types, ecrans ?? []);
        var cfg = config ?? new ConfigGeneration();
        var configRendu = Objet(
            ("stack_back", Sql(cfg.StackBack)), ("stack_front", Sql(cfg.StackFront)), ("architecture", Sql(cfg.Architecture)),
            ("depot_gitlab_id", cfg.DepotGitlabId), ("branche_cible", cfg.BrancheCible));
        var modules = c.Modules();
        var rendu = Objet(
            ("nom", modele.Nom), ("version", modele.Version), ("statut", Sql(modele.Statut)), ("namespace_racine", modele.NamespaceRacine),
            ("sgbd", Sql(modele.SgbdCible)), ("description", modele.Description),
            ("namespace_backend", modele.NamespaceRacine + ".Backend"), ("dossier_backend", "src/" + modele.NamespaceRacine + "-Backend"),
            ("projet_backend", modele.NamespaceRacine + "-Backend"), ("prefixe", FonctionsNommage.Pascal(modele.NamespaceRacine)),
            ("namespace_front", modele.NamespaceRacine + ".Front"), ("dossier_front", "src/" + modele.NamespaceRacine + "-Front"),
            ("projet_front", modele.NamespaceRacine + "-Front"),
            ("schema_sql", c.ScriptSql()),
            ("contexte", FonctionsNommage.Pascal(modele.NamespaceRacine) + "DbContext"),
            ("modules", Tableau(modules.Select(m => m.Module))),
            ("entites", Tableau(modules.SelectMany(m => m.Entites).Select(e => e.Entite))),
            ("enumerations", Tableau(Construction.EnumerationsTriees(modele.Modules.SelectMany(m => m.Enumerations)).Select(c.Enumeration))),
            ("associations", Tableau(c.Associations())));
        Figer(rendu);
        Figer(configRendu);
        return new ModeleRendu(rendu, configRendu, modules);
    }

    private static string Sql<T>(T valeur) where T : struct, Enum => ValeurEnumSql.VersSql(valeur);

    private static string? Sql<T>(T? valeur) where T : struct, Enum => valeur is { } v ? ValeurEnumSql.VersSql(v) : null;

    internal static ScriptObject Objet(params (string Cle, object? Valeur)[] membres)
    {
        var o = new ScriptObject();
        foreach (var (cle, valeur) in membres)
        {
            o[cle] = valeur;
        }

        return o;
    }

    private static ScriptArray Tableau(IEnumerable<object> elements) => [.. elements];

    /// <summary>Lecture seule récursive : un template ne peut pas modifier le modèle partagé par les rendus suivants.</summary>
    internal static void Figer(object? valeur)
    {
        if (valeur is ScriptObject o && !o.IsReadOnly)
        {
            foreach (var v in o.Values.ToList())
            {
                Figer(v);
            }

            ((IScriptObject)o).IsReadOnly = true;
        }
        else if (valeur is ScriptArray a && !a.IsReadOnly)
        {
            foreach (var v in a)
            {
                Figer(v);
            }

            ((IScriptObject)a).IsReadOnly = true;
        }
    }

    private sealed class Construction
    {
        /// <summary>Types C# valeur des correspondances CSHARP (le reste, string ou JsonDocument, est un type référence).</summary>
        private static readonly FrozenSet<string> TypesValeur = new[]
        {
            "bool", "byte", "short", "int", "long", "decimal", "double", "float", "Guid", "DateOnly", "TimeOnly", "DateTime", "DateTimeOffset", "TimeSpan",
        }.ToFrozenSet(StringComparer.Ordinal);

        private readonly IReadOnlyList<Ecran> _ecrans;
        private readonly ModeleDomaine _modele;
        private readonly CorrespondancesTypes _types;
        private readonly IReadOnlyList<TableCalculee> _tables;
        private readonly Dictionary<Guid, Entite> _entites;
        private readonly Dictionary<Guid, Enumeration> _enumerations;
        private readonly Dictionary<Guid, Module> _modules;
        private readonly Dictionary<Guid, ColonneCalculee> _colonnes = [];
        private readonly Dictionary<Guid, ScriptObject> _attributsRendus = [];
        private readonly Dictionary<Guid, List<ScriptObject>> _navigationsRendues = [];
        private readonly Dictionary<ScriptObject, Guid> _moduleCible = [];
        private Dictionary<(Guid, Guid), string>? _nomsNavigation;

        /// <summary>FK d'une table d'entité par patte référencée (R2, R5) : colonne et table porteuse (la première rencontrée).</summary>
        private readonly Dictionary<Guid, (ColonneCalculee Colonne, TableCalculee Table)> _fkParPatte = [];

        public Construction(ModeleDomaine modele, CorrespondancesTypes types, IReadOnlyList<Ecran> ecrans)
        {
            _ecrans = ecrans;
            _modele = modele;
            _types = types;
            _tables = TransformationMcdMld.Calculer(modele, types.Postgresql);
            _entites = modele.Modules.SelectMany(m => m.Entites).ToDictionary(e => e.Id);
            _enumerations = modele.Modules.SelectMany(m => m.Enumerations).ToDictionary(e => e.Id);
            _modules = modele.Modules.ToDictionary(m => m.Id);
            var entiteDe = _entites.Values.SelectMany(e => e.Attributs).ToDictionary(a => a.Id, a => a.EntiteId);
            // Colonne d'un attribut : celle de la table de son entité d'abord (TPC répète les colonnes héritées), sinon la première rencontrée.
            foreach (var propre in new[] { true, false })
            {
                foreach (var t in _tables)
                {
                    foreach (var col in t.Colonnes)
                    {
                        if (col.AttributSourceId is { } a && propre == (entiteDe.TryGetValue(a, out var e) && e == t.EntiteSourceId))
                        {
                            _colonnes.TryAdd(a, col);
                        }
                    }
                }
            }

            foreach (var t in _tables.Where(t => !t.EstTableAssociation))
            {
                foreach (var col in t.Colonnes)
                {
                    if (col.PatteSourceId is { } p)
                    {
                        _fkParPatte.TryAdd(p, (col, t));
                    }
                }
            }
        }

        public List<(string Element, ScriptObject Module, List<(string Element, ScriptObject Entite)> Entites)> Modules() =>
        [
            .. _modele.Modules.OrderBy(m => m.Ordre).ThenBy(m => m.Code, StringComparer.Ordinal).ThenBy(m => m.Id).Select(m =>
            {
                var resume = Objet(("code", m.Code), ("nom", m.Nom), ("schema", m.SchemaBd), ("namespace", m.Namespace));
                var entites = m.Entites.OrderBy(e => e.NomTechnique, StringComparer.Ordinal).ThenBy(e => e.Id)
                    .Select(e => ($"entite:{m.Code}.{e.NomTechnique}", Entite(e, resume))).ToList();
                var module = Objet(("code", m.Code), ("nom", m.Nom), ("schema", m.SchemaBd), ("namespace", m.Namespace), ("ordre", (int)m.Ordre),
                    ("entites", Tableau(entites.Select(e => e.Item2))),
                    ("enumerations", Tableau(EnumerationsTriees(m.Enumerations).Select(Enumeration))));
                return ($"module:{m.Code}", module, entites);
            }),
        ];

        /// <summary>Script DDL du MLD calculé (même source que les noms des configurations EF).</summary>
        public string ScriptSql() => GenerateurMpdPostgres.Generer(_tables);

        public static IEnumerable<Enumeration> EnumerationsTriees(IEnumerable<Enumeration> enumerations) =>
            enumerations.OrderBy(e => e.NomTechnique, StringComparer.Ordinal).ThenBy(e => e.Id);

        public ScriptObject Enumeration(Enumeration e) => Objet(
            ("nom", e.Nom), ("nom_technique", e.NomTechnique), ("classe", FonctionsNommage.Pascal(e.NomTechnique)), ("stockage", Sql(e.Stockage)),
            ("description", e.Description), ("module", _modules.GetValueOrDefault(e.ModuleId)?.Code),
            ("module_namespace", _modules.GetValueOrDefault(e.ModuleId)?.Namespace),
            ("valeurs", Tableau(e.ValeurEnumerations.OrderBy(v => v.Ordre).ThenBy(v => v.Code, StringComparer.Ordinal).ThenBy(v => v.Id)
                .Select(v => Objet(("code", v.Code), ("membre", Membre(v.Code)), ("libelle", v.Libelle), ("valeur", v.Valeur),
                    ("valeur_entier", v.Valeur ?? v.Ordre), ("ordre", (int)v.Ordre))))));

        /// <summary>Membre C# d'une valeur : PascalCase du code, préfixé de <c>Valeur</c> s'il ne commence pas par une lettre (code <c>1</c> → <c>Valeur1</c>).</summary>
        private static string Membre(string code)
        {
            var membre = FonctionsNommage.Pascal(code);
            return membre.Length > 0 && char.IsAsciiLetter(membre[0]) ? membre : "Valeur" + membre;
        }

        public IEnumerable<ScriptObject> Associations() =>
            _modele.Associations.OrderBy(a => a.NomTechnique, StringComparer.Ordinal).ThenBy(a => a.Id).Select(a => Objet(
                ("nom", a.Nom), ("nom_technique", a.NomTechnique), ("nature", Sql(a.Nature)), ("regle_suppression", Sql(a.RegleSuppression)),
                ("description", a.Description), ("table_association", TableAssociation(a)),
                ("pattes", Tableau(a.Pattes.OrderBy(p => p.Ordre).ThenBy(p => p.Id).Select(p => Objet(
                    ("entite", _entites.TryGetValue(p.EntiteId, out var e) ? FonctionsNommage.Pascal(e.NomTechnique) : null),
                    ("entite_nom_technique", e?.NomTechnique), ("card_min", (int)p.CardMin), ("card_max", Sql(p.CardMax)), ("role", p.Role),
                    ("nom_navigation", p.NomNavigation), ("est_navigable", p.EstNavigable), ("ordre", (int)p.Ordre))))),
                ("attributs", Tableau(Attributs(a.Attributs)))));

        private TableCalculee? TableAssociationCalculee(Association a) => _tables.FirstOrDefault(t => t.AssociationSourceId == a.Id);

        private ScriptObject? TableAssociation(Association a) =>
            TableAssociationCalculee(a) is { } t ? Objet(("schema", t.Schema), ("nom", t.Nom)) : null;

        private Entite? Parent(Entite e) => e.EntiteParentId is { } p ? _entites.GetValueOrDefault(p) : null;

        /// <summary>L'entité puis ses ancêtres jusqu'à la racine (arrêt sur un élément déjà vu).</summary>
        private List<Entite> Lignee(Entite e)
        {
            var lignee = new List<Entite>();
            for (Entite? c = e; c is not null && !lignee.Contains(c); c = Parent(c))
            {
                lignee.Add(c);
            }

            return lignee;
        }

        /// <summary>Table qui porte les lignes de l'entité : la sienne, sinon celle de l'ancêtre le plus proche qui en a une (TPH).</summary>
        private TableCalculee? Table(Entite e) =>
            Lignee(e).Select(c => _tables.FirstOrDefault(t => t.EntiteSourceId == c.Id)).FirstOrDefault(t => t is not null);

        private ScriptObject Entite(Entite e, ScriptObject module)
        {
            var classe = FonctionsNommage.Pascal(e.NomTechnique);
            var table = Table(e);
            var parent = Parent(e);
            var lignee = Lignee(e);
            var racine = lignee[^1];
            var ancetres = Enumerable.Reverse(lignee).ToList(); // racine d'abord
            var strategie = racine.StrategieHeritage ?? StrategieHeritage.Tph;
            var tablePropre = _tables.FirstOrDefault(t => t.EntiteSourceId == e.Id);
            var navigations = Navigations(e);
            var concretesTph = racine == e && strategie == StrategieHeritage.Tph
                               && tablePropre?.Colonnes.Any(c => c is { Nom: "discriminant", AttributSourceId: null, PatteSourceId: null }) == true
                ? _entites.Values.Where(x => !x.EstAbstraite && x.Stereotype is Stereotype.Entite or Stereotype.Referentiel && Lignee(x)[^1] == e)
                    .OrderBy(x => x.NomTechnique, StringComparer.Ordinal).ThenBy(x => x.Id)
                    .Select(x => Objet(("classe", FonctionsNommage.Pascal(x.NomTechnique)), ("valeur", x.NomTechnique))).ToList()
                : [];

            // Propriétés propres par colonne (attributs persistés et FK portées) : seules les contraintes et index entièrement propres sont configurés ici.
            var proprietes = e.Attributs.Where(a => _colonnes.ContainsKey(a.Id) && !EstCle(a))
                .Select(a => (Colonne: _colonnes[a.Id].Nom, Propriete: FonctionsNommage.Pascal(a.NomTechnique)))
                .Concat(navigations.Where(n => (string?)n["type"] == "REFERENCE").Select(n => (Colonne: (string)n["colonne_fk"]!, Propriete: (string)n["propriete_fk"]!)))
                .GroupBy(x => x.Colonne, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.First().Propriete, StringComparer.Ordinal);
            var uniques = (table?.Contraintes ?? []).Where(c => c.Type == TypeContrainte.Unique && c.Colonnes.All(proprietes.ContainsKey))
                .Select(c => Objet(("nom", c.Nom), ("proprietes", Tableau(c.Colonnes.Select(col => proprietes[col])))));
            var checks = (tablePropre?.Contraintes ?? []).Where(c => c.Type == TypeContrainte.Check)
                .Select(c => Objet(("nom", c.Nom), ("expression", c.Expression)));
            var attributsPropres = e.Attributs.ToDictionary(a => a.Id);
            var index = e.IndexEntites.OrderBy(i => i.Nom, StringComparer.Ordinal).ThenBy(i => i.Id)
                .Select(i => (Index: i, Attributs: i.IndexAttributs.OrderBy(x => x.Ordre).ThenBy(x => x.Id).Select(x => attributsPropres.GetValueOrDefault(x.AttributId)).ToList()))
                .Where(x => x.Attributs.Count > 0 && x.Attributs.All(a => a is not null && _colonnes.ContainsKey(a.Id) && !EstCle(a)))
                .Select(x => Objet(("nom", x.Index.Nom), ("est_unique", x.Index.EstUnique),
                    ("proprietes", Tableau(x.Attributs.Select(a => FonctionsNommage.Pascal(a!.NomTechnique))))));

            // Namespaces des autres modules : énumérations et cibles de navigation de la lignée (DTO, mapper), module du parent.
            var namespacesLies = ancetres.SelectMany(x => x.Attributs).Select(a => a.EnumerationId is { } id ? _enumerations.GetValueOrDefault(id)?.ModuleId : null)
                .Concat(ancetres.SelectMany(Navigations).Where(n => (string?)n["type"] != "AUTRE").Select(n => (Guid?)_moduleCible[n]))
                .Concat(parent is null ? [] : [parent.ModuleId])
                .Where(id => id is not null && id != e.ModuleId).Select(id => _modules.GetValueOrDefault(id!.Value)?.Namespace)
                .OfType<string>().Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal);
            return Objet(
                ("classe", classe), ("nom", e.Nom), ("nom_technique", e.NomTechnique), ("nom_pluriel", e.NomPluriel), ("libelle", e.LibelleUi ?? e.Nom),
                ("description", e.Description), ("stereotype", Sql(e.Stereotype)), ("est_abstraite", e.EstAbstraite),
                ("strategie_heritage", Sql(e.StrategieHeritage)), ("parent", parent is null ? null : FonctionsNommage.Pascal(parent.NomTechnique)),
                ("est_racine_agregat", e.EstRacineAgregat), ("avec_audit", e.AvecAudit), ("avec_suppression_logique", e.AvecSuppressionLogique),
                ("avec_concurrence", e.AvecConcurrence), ("generer_api", e.GenererApi), ("generer_pages", e.GenererPages),
                ("module", module), ("table", table is null ? null : Objet(("schema", table.Schema), ("nom", table.Nom))),
                ("dto", Objet(("lecture", classe + "Dto"), ("creation", "Creer" + classe + "Dto"), ("modification", "Modifier" + classe + "Dto"),
                    ("liste", classe + "ListeDto"))),
                ("attribut_libelle", e.Attributs.FirstOrDefault(a => a.Id == e.AttributLibelleId)?.NomTechnique),
                ("attributs", Tableau(Attributs(e.Attributs))),
                ("navigations", Tableau(navigations)),
                ("table_propre", tablePropre is not null), ("strategie", Sql(strategie)), ("est_racine_hierarchie", parent is null),
                ("concretes_tph", Tableau(concretesTph)),
                ("audit_effectif", racine.AvecAudit), ("suppression_effective", racine.AvecSuppressionLogique), ("concurrence_effective", racine.AvecConcurrence),
                ("jeton", ancetres.SelectMany(x => x.Attributs).Any(a => FonctionsNommage.Pascal(a.NomTechnique) == "Version") ? "VersionLigne" : "Version"),
                ("attributs_lignee", Tableau(ancetres.SelectMany(x => Attributs(x.Attributs)))),
                ("navigations_lignee", Tableau(ancetres.SelectMany(Navigations))),
                ("namespaces_lies", Tableau(namespacesLies)),
                ("uniques", Tableau(uniques)), ("checks", Tableau(checks)), ("index", Tableau(index)), ("ecran", FicheEcran(e)));
        }

        /// <summary>Fiche écran de l'entité (écran de plus petit numéro qui la cible), null sans écran : champs dans l'ordre de la fiche, contraintes effectives, actions.</summary>
        private ScriptObject? FicheEcran(Entite e)
        {
            var ecran = _ecrans.Where(x => x.EntiteId == e.Id).OrderBy(x => x.Numero).FirstOrDefault();
            if (ecran is null)
            {
                return null;
            }

            var champs = ecran.Champs.OrderBy(c => c.Ordre).ThenBy(c => c.Id).Select(c =>
            {
                var k = ContraintesChamp.Calculer(c.Attribut, c.EstObligatoire);
                return Objet(
                    ("ordre", (int)c.Ordre), ("libelle", c.Libelle), ("nom_technique", c.NomTechnique),
                    ("propriete", c.Attribut is null ? null : FonctionsNommage.Pascal(c.Attribut.NomTechnique)), ("composant", Sql(c.TypeChamp)),
                    ("est_obligatoire", k.Obligatoire), ("obligatoire_herite", k.ObligatoireHerite), ("longueur", k.LongueurMax),
                    ("regle_validation", c.RegleValidation), ("source", c.Source));
            });
            var actions = ecran.Actions.OrderBy(a => a.Ordre).ThenBy(a => a.Id).Select(a => Objet(
                ("ordre", (int)a.Ordre), ("libelle", a.Libelle), ("type", Sql(a.TypeAction)), ("endpoint_api", a.EndpointApi), ("message", a.Message),
                ("ecran_cible", _ecrans.Where(x => x.Id == a.EcranCibleId).Select(x => (int?)x.Numero).FirstOrDefault())));
            return Objet(
                ("numero", ecran.Numero), ("nom", ecran.Nom), ("type", Sql(ecran.TypeEcran)), ("statut", Sql(ecran.Statut)),
                ("champs", Tableau(champs)), ("actions", Tableau(actions)));
        }

        /// <summary>Attribut source de la colonne <c>id</c> (R1) : c'est la propriété Id de l'entité, jamais redéclarée.</summary>
        private bool EstCle(Attribut a) => _colonnes.TryGetValue(a.Id, out var c) && c.EstClePrimaire;

        private IEnumerable<ScriptObject> Attributs(IEnumerable<Attribut> attributs) =>
            attributs.OrderBy(a => a.Ordre).ThenBy(a => a.NomTechnique, StringComparer.Ordinal).ThenBy(a => a.Id).Select(Attribut);

        private ScriptObject Attribut(Attribut a)
        {
            if (_attributsRendus.TryGetValue(a.Id, out var deja))
            {
                return deja;
            }

            var enumeration = a.EnumerationId is { } id ? _enumerations.GetValueOrDefault(id) : null;
            var classeEnum = enumeration is null ? null : FonctionsNommage.Pascal(enumeration.NomTechnique);
            var typeCs = (_types.Csharp.TryGetValue(a.TypeLogique, out var cs)
                    ? cs
                    : throw new InvalidOperationException($"Aucune correspondance de type CSHARP pour le type logique {Sql(a.TypeLogique)}."))
                .Replace("{enumeration}", classeEnum ?? "string", StringComparison.Ordinal);
            var nullable = !(a.EstObligatoire || a.EstIdentifiant);
            var colonne = _colonnes.GetValueOrDefault(a.Id);
            return _attributsRendus[a.Id] = Objet(
                ("nom", a.Nom), ("nom_technique", a.NomTechnique), ("propriete", FonctionsNommage.Pascal(a.NomTechnique)), ("libelle", a.LibelleUi ?? a.Nom),
                ("type_logique", Sql(a.TypeLogique)), ("type_cs", nullable ? typeCs + "?" : typeCs), ("type_cs_base", typeCs),
                ("type_sql", colonne?.TypePhysique), ("colonne", colonne?.Nom), ("colonne_nullable", colonne?.EstNullable), ("est_nullable", nullable),
                ("longueur", a.Longueur), ("precision", (int?)a.PrecisionNum), ("echelle", (int?)a.Echelle), ("est_identifiant", a.EstIdentifiant),
                ("est_obligatoire", a.EstObligatoire), ("est_unique", a.EstUnique), ("est_calcule", a.EstCalcule), ("valeur_defaut", a.ValeurDefaut),
                ("visibilite", Sql(a.Visibilite)), ("regex", a.RegexValidation), ("valeur_min", a.ValeurMin), ("valeur_max", a.ValeurMax),
                ("controle_ui", Sql(a.ControleUi)), ("afficher_dans_liste", a.AfficherDansListe), ("est_filtrable", a.EstFiltrable),
                ("est_triable", a.EstTriable), ("ordre", (int)a.Ordre), ("enumeration", classeEnum),
                ("enumeration_namespace", enumeration is null ? null : _modules.GetValueOrDefault(enumeration.ModuleId)?.Namespace),
                ("enumeration_stockage", enumeration is null ? null : Sql(enumeration.Stockage)),
                ("est_cle", colonne?.EstClePrimaire == true), ("est_valeur", enumeration is not null || TypesValeur.Contains(typeCs)),
                ("valeur_min_cs", LitteralNumerique(a.ValeurMin, typeCs)), ("valeur_max_cs", LitteralNumerique(a.ValeurMax, typeCs)));
        }

        /// <summary>Borne de validation en littéral C# (<c>10</c>, <c>2.5m</c>) : seulement pour un type numérique et une borne qui est un nombre.</summary>
        private static string? LitteralNumerique(string? valeur, string typeCs)
        {
            var culture = CultureInfo.InvariantCulture;
            return typeCs switch
            {
                "int" or "long" or "short" when long.TryParse(valeur, NumberStyles.Integer, culture, out var l) => l.ToString(culture),
                "decimal" when decimal.TryParse(valeur, NumberStyles.Float, culture, out var d) => d.ToString(culture) + "m",
                "double" when double.TryParse(valeur, NumberStyles.Float, culture, out var f) && double.IsFinite(f) => f.ToString("R", culture) + "d",
                _ => null,
            };
        }

        /// <summary>
        /// Nom de la navigation de la patte <paramref name="source"/> vers la patte <paramref name="visee"/> : nom saisi sur la patte visée, sinon PascalCase
        /// du rôle ou du nom technique visé, au pluriel (dernier mot) si la patte source est (x,N).
        /// </summary>
        private string NomNavigation(Patte source, Patte visee)
        {
            _nomsNavigation ??= NomsNavigation();
            return _nomsNavigation.TryGetValue((source.Id, visee.Id), out var nom) ? nom : NomNavigationBrut(source, visee);
        }

        private string NomNavigationBrut(Patte source, Patte visee)
        {
            var defaut = visee.Role ?? _entites[visee.EntiteId].NomTechnique;
            return FonctionsNommage.Pascal(visee.NomNavigation ?? (source.CardMax == CardinaliteMax.N ? PlurielFrancais.Pluriel(defaut) : defaut));
        }

        /// <summary>
        /// Noms de navigation uniques par entité : un nom déjà pris (autre navigation, attribut, <c>Id</c>, nom de la classe) reçoit le rôle de la patte
        /// source (FK nommée par ce rôle : <c>Projets</c> → <c>ProjetsChefProjet</c>), puis le nom de l'association, puis un numéro. Sans collision, le nom
        /// brut est gardé.
        /// </summary>
        private Dictionary<(Guid, Guid), string> NomsNavigation()
        {
            var noms = new Dictionary<(Guid, Guid), string>();
            var pattes = _modele.Associations.OrderBy(a => a.NomTechnique, StringComparer.Ordinal).ThenBy(a => a.Id)
                .SelectMany(a => a.Pattes.OrderBy(p => p.Ordre).ThenBy(p => p.Id).SelectMany(s => a.Pattes.OrderBy(p => p.Ordre).ThenBy(p => p.Id)
                    .Where(v => v != s && _entites.ContainsKey(v.EntiteId)).Select(v => (Association: a, Source: s, Visee: v))))
                .ToList();
            foreach (var e in _entites.Values)
            {
                var liste = pattes.Where(x => x.Source.EntiteId == e.Id).Select(x => (x.Association, x.Source, x.Visee, Brut: NomNavigationBrut(x.Source, x.Visee))).ToList();
                var pris = e.Attributs.Select(a => FonctionsNommage.Pascal(a.NomTechnique)).Append("Id").Append(FonctionsNommage.Pascal(e.NomTechnique))
                    .ToHashSet(StringComparer.Ordinal);
                var enConflit = liste.GroupBy(x => x.Brut, StringComparer.Ordinal).Where(g => g.Count() > 1 || pris.Contains(g.Key)).Select(g => g.Key)
                    .ToHashSet(StringComparer.Ordinal);
                pris.UnionWith(liste.Select(x => x.Brut).Where(n => !enConflit.Contains(n)));
                foreach (var (association, source, visee, brut) in liste)
                {
                    var nom = brut;
                    if (enConflit.Contains(brut))
                    {
                        nom = new[] { source.Role, association.NomTechnique }.OfType<string>().Select(s => brut + FonctionsNommage.Pascal(s))
                            .Concat(Enumerable.Range(2, int.MaxValue - 2).Select(i => brut + i.ToString(CultureInfo.InvariantCulture)))
                            .First(n => !pris.Contains(n));
                        pris.Add(nom);
                    }

                    noms[(source.Id, visee.Id)] = nom;
                }
            }

            return noms;
        }

        /// <summary>FK de la colonne dans la table : nom de contrainte et membre de <c>DeleteBehavior</c> (aucune si la cible n'a pas de table).</summary>
        private static (string? Nom, string? OnDelete) Cle(TableCalculee table, string colonne) =>
            table.ClesEtrangeres.FirstOrDefault(c => c.Colonne == colonne) is { } cle
                ? (cle.Nom, cle.OnDelete switch { RegleSuppression.Cascade => "Cascade", RegleSuppression.SetNull => "SetNull", _ => "Restrict" })
                : (null, null);

        /// <summary>Propriété libellé de l'entité ou de son ancêtre le plus proche qui en déclare une (liste déroulante <c>{X}Libelle</c>).</summary>
        private string? Libelle(Entite e) =>
            Lignee(e).Select(x => x.Attributs.FirstOrDefault(a => a.Id == x.AttributLibelleId)).FirstOrDefault(a => a is not null) is { } l
                ? FonctionsNommage.Pascal(l.NomTechnique)
                : null;

        /// <summary>
        /// Une navigation par autre patte de chaque association de l'entité. Multiplicité : patte de l'entité (convention MERISE, la cardinalité
        /// se lit à côté de l'entité qu'elle décrit). Nom et navigabilité : patte visée (son rôle nomme aussi la FK, R2) ; nom par défaut :
        /// PascalCase du rôle ou du nom technique visé, au pluriel (dernier mot) pour une collection. Type, colonnes et contraintes : MLD calculé.
        /// </summary>
        private List<ScriptObject> Navigations(Entite e)
        {
            if (_navigationsRendues.TryGetValue(e.Id, out var deja))
            {
                return deja;
            }

            var navigations = new List<ScriptObject>();
            foreach (var a in _modele.Associations.OrderBy(a => a.NomTechnique, StringComparer.Ordinal).ThenBy(a => a.Id))
            {
                var pattes = a.Pattes.OrderBy(p => p.Ordre).ThenBy(p => p.Id).ToList();
                var tableAssociation = TableAssociationCalculee(a);
                var nn = tableAssociation is not null && pattes.Count == 2 && a.Attributs.Count == 0 && pattes.All(p => p.CardMax == CardinaliteMax.N);
                // N_N : configurée une seule fois, depuis la première patte dont la navigation vers l'autre est navigable.
                var configurante = nn ? pattes.FirstOrDefault(p => pattes.Any(v => v != p && v.EstNavigable)) : null;
                foreach (var source in pattes.Where(p => p.EntiteId == e.Id))
                {
                    foreach (var visee in pattes.Where(p => p != source && _entites.ContainsKey(p.EntiteId)))
                    {
                        var cible = _entites[visee.EntiteId];
                        var reference = tableAssociation is null && _fkParPatte.TryGetValue(visee.Id, out var portee) ? portee : default;
                        var type = nn ? "N_N"
                            : tableAssociation is not null ? "AUTRE"
                            : reference.Colonne is not null ? "REFERENCE"
                            : _fkParPatte.ContainsKey(source.Id) ? "INVERSE"
                            : "AUTRE";
                        var (contrainte, onDelete) = reference.Colonne is null ? (null, null) : Cle(reference.Table, reference.Colonne.Nom);
                        var colSource = nn ? tableAssociation!.Colonnes.First(c => c.PatteSourceId == source.Id).Nom : null;
                        var colCible = nn ? tableAssociation!.Colonnes.First(c => c.PatteSourceId == visee.Id).Nom : null;
                        var (cleSource, onDeleteSource) = nn ? Cle(tableAssociation!, colSource!) : (null, null);
                        var (cleCible, onDeleteCible) = nn ? Cle(tableAssociation!, colCible!) : (null, null);
                        var navigation = Objet(
                            ("nom", NomNavigation(source, visee)),
                            ("cible", FonctionsNommage.Pascal(cible.NomTechnique)), ("cible_nom_technique", cible.NomTechnique),
                            ("cible_module", _modules.GetValueOrDefault(cible.ModuleId)?.Code),
                            ("est_collection", source.CardMax == CardinaliteMax.N), ("est_obligatoire", source.CardMin == 1),
                            ("card_min", (int)source.CardMin), ("card_max", Sql(source.CardMax)),
                            ("cible_card_min", (int)visee.CardMin), ("cible_card_max", Sql(visee.CardMax)),
                            ("est_navigable", visee.EstNavigable), ("role", visee.Role), ("association", a.NomTechnique),
                            ("nature", Sql(a.Nature)), ("regle_suppression", Sql(a.RegleSuppression)),
                            ("colonne_fk", reference.Colonne?.Nom), ("table_association", TableAssociation(a)),
                            ("type", type), ("cible_namespace", _modules.GetValueOrDefault(cible.ModuleId)?.Namespace), ("cible_libelle", Libelle(cible)),
                            ("inverse", source.EstNavigable ? NomNavigation(visee, source) : null), ("inverse_est_collection", visee.CardMax == CardinaliteMax.N),
                            ("propriete_fk", reference.Colonne is null ? null : FonctionsNommage.Pascal(reference.Colonne.Nom)),
                            ("fk_nullable", reference.Colonne?.EstNullable), ("type_fk", reference.Colonne is null ? null : reference.Colonne.EstNullable ? "Guid?" : "Guid"), ("contrainte_fk", contrainte), ("on_delete", onDelete),
                            ("configurer", type == "REFERENCE" || (nn && source == configurante)),
                            ("colonne_source", colSource), ("colonne_cible", colCible),
                            ("propriete_source", colSource is null ? null : FonctionsNommage.Pascal(colSource)),
                            ("propriete_cible", colCible is null ? null : FonctionsNommage.Pascal(colCible)),
                            ("contrainte_source", cleSource), ("contrainte_cible", cleCible), ("on_delete_source", onDeleteSource), ("on_delete_cible", onDeleteCible),
                            ("unique", nn ? tableAssociation!.Contraintes.FirstOrDefault(c => c.Type == TypeContrainte.Unique)?.Nom : null));
                        navigations.Add(navigation);
                        _moduleCible[navigation] = cible.ModuleId;
                    }
                }
            }

            return _navigationsRendues[e.Id] = navigations;
        }
    }
}
