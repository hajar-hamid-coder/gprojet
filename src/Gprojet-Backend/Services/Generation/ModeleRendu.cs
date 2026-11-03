using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Modelisation;
using Gprojet.Backend.Services.Modelisation;
using Scriban.Runtime;

namespace Gprojet.Backend.Services.Generation;

/// <summary>
/// Modèle de rendu des templates, construit une fois par génération en LECTURE du modèle (aucune écriture : pas de restriction de statut).
/// Il n'expose que des <see cref="ScriptObject"/> / <see cref="ScriptArray"/> de valeurs simples (chaînes, booléens, entiers), figés en lecture
/// seule : aucun objet .NET n'est atteignable par réflexion depuis un template. Clés en snake_case, valeurs d'énumérations au format SQL
/// (<c>ENTITE</c>, <c>DOTNET_10</c>, cardinalités <c>1</c> / <c>N</c>). Noms de tables et de colonnes : <see cref="TransformationMcdMld"/> (source unique).
/// <list type="bullet">
/// <item><c>modele</c> : nom, version, statut, namespace_racine, sgbd, description, modules, entites, enumerations, associations.</item>
/// <item><c>config</c> : stack_back, stack_front, architecture, depot_gitlab_id, branche_cible (valeurs par défaut sans configuration).</item>
/// <item><c>module</c> : code, nom, schema, namespace, ordre, entites, enumerations.</item>
/// <item><c>entite</c> : classe (PascalCase du nom technique), nom, nom_technique, nom_pluriel, libelle, description, stereotype, est_abstraite,
/// strategie_heritage, parent (classe), options (est_racine_agregat, avec_audit, avec_suppression_logique, avec_concurrence, generer_api, generer_pages),
/// module {code, nom, schema, namespace}, table {schema, nom}, dto {lecture, creation, modification, liste}, attribut_libelle, attributs, navigations.</item>
/// <item><c>attribut</c> : nom, nom_technique, propriete, libelle, type_logique, type_cs (suffixe <c>?</c> si non obligatoire), type_cs_base, type_sql,
/// colonne, colonne_nullable, est_nullable, longueur, precision, echelle, est_identifiant, est_obligatoire, est_unique, est_calcule, valeur_defaut,
/// visibilite, regex, valeur_min, valeur_max, controle_ui, afficher_dans_liste, est_filtrable, est_triable, ordre, enumeration (classe).</item>
/// <item><c>navigation</c> (de l'entité vers l'autre patte d'une de ses associations) : nom, cible (classe), cible_nom_technique, cible_module,
/// est_collection et est_obligatoire (cardinalités MERISE de la patte de l'entité), card_min, card_max, cible_card_min, cible_card_max,
/// est_navigable, role, association, nature, regle_suppression, colonne_fk (FK portée par la table de l'entité), table_association {schema, nom}.</item>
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

    public static ModeleRendu Construire(ModeleDomaine modele, CorrespondancesTypes types, ConfigGeneration? config)
    {
        ArgumentNullException.ThrowIfNull(modele);
        ArgumentNullException.ThrowIfNull(types);
        var c = new Construction(modele, types);
        var cfg = config ?? new ConfigGeneration();
        var configRendu = Objet(
            ("stack_back", Sql(cfg.StackBack)), ("stack_front", Sql(cfg.StackFront)), ("architecture", Sql(cfg.Architecture)),
            ("depot_gitlab_id", cfg.DepotGitlabId), ("branche_cible", cfg.BrancheCible));
        var modules = c.Modules();
        var rendu = Objet(
            ("nom", modele.Nom), ("version", modele.Version), ("statut", Sql(modele.Statut)), ("namespace_racine", modele.NamespaceRacine),
            ("sgbd", Sql(modele.SgbdCible)), ("description", modele.Description),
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
        private readonly ModeleDomaine _modele;
        private readonly CorrespondancesTypes _types;
        private readonly IReadOnlyList<TableCalculee> _tables;
        private readonly Dictionary<Guid, Entite> _entites;
        private readonly Dictionary<Guid, Enumeration> _enumerations;
        private readonly Dictionary<Guid, ColonneCalculee> _colonnes = [];
        private readonly Dictionary<Guid, ScriptObject> _attributsRendus = [];

        public Construction(ModeleDomaine modele, CorrespondancesTypes types)
        {
            _modele = modele;
            _types = types;
            _tables = TransformationMcdMld.Calculer(modele, types.Postgresql);
            _entites = modele.Modules.SelectMany(m => m.Entites).ToDictionary(e => e.Id);
            _enumerations = modele.Modules.SelectMany(m => m.Enumerations).ToDictionary(e => e.Id);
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

        public static IEnumerable<Enumeration> EnumerationsTriees(IEnumerable<Enumeration> enumerations) =>
            enumerations.OrderBy(e => e.NomTechnique, StringComparer.Ordinal).ThenBy(e => e.Id);

        public ScriptObject Enumeration(Enumeration e) => Objet(
            ("nom", e.Nom), ("nom_technique", e.NomTechnique), ("classe", FonctionsNommage.Pascal(e.NomTechnique)), ("stockage", Sql(e.Stockage)),
            ("description", e.Description), ("module", _modele.Modules.FirstOrDefault(m => m.Id == e.ModuleId)?.Code),
            ("valeurs", Tableau(e.ValeurEnumerations.OrderBy(v => v.Ordre).ThenBy(v => v.Code, StringComparer.Ordinal).ThenBy(v => v.Id)
                .Select(v => Objet(("code", v.Code), ("libelle", v.Libelle), ("valeur", v.Valeur), ("ordre", (int)v.Ordre))))));

        public IEnumerable<ScriptObject> Associations() =>
            _modele.Associations.OrderBy(a => a.NomTechnique, StringComparer.Ordinal).ThenBy(a => a.Id).Select(a => Objet(
                ("nom", a.Nom), ("nom_technique", a.NomTechnique), ("nature", Sql(a.Nature)), ("regle_suppression", Sql(a.RegleSuppression)),
                ("description", a.Description), ("table_association", TableAssociation(a)),
                ("pattes", Tableau(a.Pattes.OrderBy(p => p.Ordre).ThenBy(p => p.Id).Select(p => Objet(
                    ("entite", _entites.TryGetValue(p.EntiteId, out var e) ? FonctionsNommage.Pascal(e.NomTechnique) : null),
                    ("entite_nom_technique", e?.NomTechnique), ("card_min", (int)p.CardMin), ("card_max", Sql(p.CardMax)), ("role", p.Role),
                    ("nom_navigation", p.NomNavigation), ("est_navigable", p.EstNavigable), ("ordre", (int)p.Ordre))))),
                ("attributs", Tableau(Attributs(a.Attributs)))));

        private ScriptObject? TableAssociation(Association a) =>
            _tables.FirstOrDefault(t => t.AssociationSourceId == a.Id) is { } t ? Objet(("schema", t.Schema), ("nom", t.Nom)) : null;

        /// <summary>Table qui porte les lignes de l'entité : la sienne, sinon celle de l'ancêtre le plus proche qui en a une (TPH).</summary>
        private TableCalculee? Table(Entite e)
        {
            var vues = new HashSet<Guid>();
            for (Entite? c = e; c is not null && vues.Add(c.Id); c = c.EntiteParentId is { } p ? _entites.GetValueOrDefault(p) : null)
            {
                if (_tables.FirstOrDefault(t => t.EntiteSourceId == c.Id) is { } table)
                {
                    return table;
                }
            }

            return null;
        }

        private ScriptObject Entite(Entite e, ScriptObject module)
        {
            var classe = FonctionsNommage.Pascal(e.NomTechnique);
            var table = Table(e);
            var parent = e.EntiteParentId is { } p ? _entites.GetValueOrDefault(p) : null;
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
                ("navigations", Tableau(Navigations(e, table))));
        }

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
                ("est_triable", a.EstTriable), ("ordre", (int)a.Ordre), ("enumeration", classeEnum));
        }

        /// <summary>
        /// Une navigation par autre patte de chaque association de l'entité. Multiplicité : patte de l'entité (convention MERISE, la cardinalité
        /// se lit à côté de l'entité qu'elle décrit). Nom et navigabilité : patte visée (son rôle nomme aussi la FK, R2) ; nom par défaut :
        /// PascalCase du rôle ou du nom technique visé, au pluriel (dernier mot) pour une collection.
        /// </summary>
        private IEnumerable<ScriptObject> Navigations(Entite e, TableCalculee? table)
        {
            foreach (var a in _modele.Associations.OrderBy(a => a.NomTechnique, StringComparer.Ordinal).ThenBy(a => a.Id))
            {
                var pattes = a.Pattes.OrderBy(p => p.Ordre).ThenBy(p => p.Id).ToList();
                var tableAssociation = TableAssociation(a);
                foreach (var source in pattes.Where(p => p.EntiteId == e.Id))
                {
                    foreach (var visee in pattes.Where(p => p != source && _entites.ContainsKey(p.EntiteId)))
                    {
                        var cible = _entites[visee.EntiteId];
                        var collection = source.CardMax == CardinaliteMax.N;
                        var defaut = visee.Role ?? cible.NomTechnique;
                        var fk = tableAssociation is null ? table?.Colonnes.FirstOrDefault(c => c.PatteSourceId == visee.Id)?.Nom : null;
                        yield return Objet(
                            ("nom", FonctionsNommage.Pascal(visee.NomNavigation ?? (collection ? PlurielFrancais.Pluriel(defaut) : defaut))),
                            ("cible", FonctionsNommage.Pascal(cible.NomTechnique)), ("cible_nom_technique", cible.NomTechnique),
                            ("cible_module", _modele.Modules.FirstOrDefault(m => m.Id == cible.ModuleId)?.Code),
                            ("est_collection", collection), ("est_obligatoire", source.CardMin == 1),
                            ("card_min", (int)source.CardMin), ("card_max", Sql(source.CardMax)),
                            ("cible_card_min", (int)visee.CardMin), ("cible_card_max", Sql(visee.CardMax)),
                            ("est_navigable", visee.EstNavigable), ("role", visee.Role), ("association", a.NomTechnique),
                            ("nature", Sql(a.Nature)), ("regle_suppression", Sql(a.RegleSuppression)),
                            ("colonne_fk", fk), ("table_association", tableAssociation));
                    }
                }
            }
        }
    }
}
