using Gprojet.Backend.Entities.Modelisation;
using ColonneDerivee = (string Nom, Gprojet.Backend.Services.Modelisation.TypeElementModele? Type, System.Guid Id, string Element);

namespace Gprojet.Backend.Services.Modelisation;

/// <summary>
/// Contrôle de cohérence d'un modèle chargé en entier (modules → entités → attributs, modules → énumérations → valeurs,
/// associations → pattes et attributs), composant pur. Règles :
/// <list type="number">
/// <item>Entité sans identifiant : une entité ENTITE / REFERENTIEL racine de sa hiérarchie (les sous-entités héritent) sans attribut <c>est_identifiant</c>.</item>
/// <item>Association incomplète : moins de 2 pattes.</item>
/// <item>Cardinalités : <c>card_min</c> hors {0, 1} ; binaire (1,1)—(1,1), irréalisable (deux FK NOT NULL croisées).</item>
/// <item>Héritage cyclique, de longueur quelconque (un défaut par cycle, sur son membre de plus petit nom) ; les entités du cycle sont exclues des autres règles.</item>
/// <item>Noms en conflit, avec la dérivation MCD → MLD (R1-R7, 03-mcd.md §8) : deux sources → même table <c>schema.nom</c> ; deux colonnes de même nom dans une table
/// (colonnes techniques, système PostgreSQL, attributs non calculés, FK dérivées des pattes).</item>
/// <item>Libellé absent : une entité REFERENTIEL, ou référencée par une FK ou une table d'association (liste déroulante <c>{X}Libelle</c>), sans attribut libellé (hérité accepté).</item>
/// <item>Énumération sans valeur.</item>
/// </list>
/// Dérivation des noms (à reprendre telle quelle par le générateur P11) — table d'entité : <c>module.schema_bd . entite.nom_technique</c> ; héritage selon la stratégie
/// de la racine (TPH par défaut : sous-entités dans la table racine ; TPT : une table par entité ; TPC : une table par entité concrète avec les colonnes héritées) ;
/// colonnes : <c>id</c>, système (<c>xmin</c>…), audit et suppression logique selon les options, attributs non calculés (un identifiant UUID nommé <c>id</c> est la PK),
/// FK <c>(rôle de la patte référencée ?? nom technique de l'entité référencée)_id</c> côté patte de cardinalité max 1 (deux max 1 : côté min 1, sinon seconde patte) ;
/// table d'association (n-aire, porteuse ou N—N) : <c>schema de l'entité de la 1re patte . association.nom_technique</c>, une FK par patte, ses attributs.
/// </summary>
internal sealed class ControleCoherence
{
    private static readonly string[] ColonnesSysteme = ["id", "tableoid", "xmin", "cmin", "xmax", "cmax", "ctid"];
    private static readonly string[] ColonnesAudit = ["cree_le", "cree_par", "modifie_le", "modifie_par"];
    private static readonly string[] ColonnesSuppression = ["est_supprime", "supprime_le", "supprime_par"];

    private readonly Dictionary<Guid, Module> _modules;
    private readonly List<Entite> _entites;
    private readonly Dictionary<Guid, Entite> _parId;
    private readonly List<Association> _associations;
    private readonly List<DefautCoherence> _defauts = [];
    private readonly HashSet<Guid> _cycliques = [];
    private readonly HashSet<Guid> _referencees = [];
    private readonly Dictionary<Guid, List<ColonneDerivee>> _clesEtrangeres = [];
    private readonly List<(string Schema, string Nom, TypeElementModele Type, Guid Id, string Element, List<ColonneDerivee> Colonnes)> _tables = [];

    private ControleCoherence(ModeleDomaine modele)
    {
        _modules = modele.Modules.ToDictionary(m => m.Id);
        _entites = [.. modele.Modules.OrderBy(m => m.Ordre).ThenBy(m => m.Code, StringComparer.Ordinal).ThenBy(m => m.Id)
            .SelectMany(m => m.Entites.OrderBy(e => e.NomTechnique, StringComparer.Ordinal).ThenBy(e => e.Id))];
        _parId = _entites.ToDictionary(e => e.Id);
        _associations = [.. modele.Associations.OrderBy(a => a.NomTechnique, StringComparer.Ordinal).ThenBy(a => a.Id)];
    }

    /// <summary>Défauts du modèle, triés par gravité, code, nom technique puis identifiant de l'élément.</summary>
    public static IReadOnlyList<DefautCoherence> Controler(ModeleDomaine modele)
    {
        ArgumentNullException.ThrowIfNull(modele);
        var c = new ControleCoherence(modele);
        c.ControlerHeritage();
        c.ControlerAssociations();
        c.ControlerEntites();
        c.ControlerNoms();
        c.ControlerEnumerations(modele);
        return [.. c._defauts.OrderBy(d => d.Gravite).ThenBy(d => d.Code, StringComparer.Ordinal)
            .ThenBy(d => d.NomTechnique, StringComparer.Ordinal).ThenBy(d => d.ElementId)];
    }

    private void Ajouter(string code, TypeElementModele type, Guid id, string nom, string message, GraviteDefaut gravite = GraviteDefaut.Erreur) =>
        _defauts.Add(new DefautCoherence(code, gravite, type, id, nom, message));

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

    private static bool ProduitTable(Entite e) => e.Stereotype is Stereotype.Entite or Stereotype.Referentiel;

    private IEnumerable<Entite> EntitesSaines => _entites.Where(e => ProduitTable(e) && !_cycliques.Contains(e.Id));

    private void ControlerHeritage()
    {
        var termine = new HashSet<Guid>();
        foreach (var depart in _entites)
        {
            var chemin = new List<Entite>();
            var c = depart;
            while (c is not null && !termine.Contains(c.Id) && !chemin.Contains(c))
            {
                chemin.Add(c);
                c = Parent(c);
            }

            if (c is not null && chemin.IndexOf(c) is var debut and >= 0)
            {
                var cycle = chemin[debut..];
                var tete = cycle.OrderBy(x => x.NomTechnique, StringComparer.Ordinal).ThenBy(x => x.Id).First();
                var i = cycle.IndexOf(tete);
                var ordre = cycle[i..].Concat(cycle[..i]).Append(tete).Select(x => x.NomTechnique);
                Ajouter(CodesDefautCoherence.HeritageCyclique, TypeElementModele.Entite, tete.Id, tete.NomTechnique,
                    $"Héritage cyclique : {string.Join(" → ", ordre)}.");
                _cycliques.UnionWith(cycle.Select(x => x.Id));
            }

            termine.UnionWith(chemin.Select(x => x.Id));
        }
    }

    private void ControlerAssociations()
    {
        foreach (var a in _associations)
        {
            var pattes = a.Pattes.OrderBy(p => p.Ordre).ThenBy(p => p.Id).ToList();
            if (pattes.Count < 2)
            {
                Ajouter(CodesDefautCoherence.AssociationIncomplete, TypeElementModele.Association, a.Id, a.NomTechnique,
                    $"L'association {a.NomTechnique} a {pattes.Count} patte(s) : il en faut au moins 2.");
                continue;
            }

            foreach (var p in pattes.Where(p => p.CardMin is not (0 or 1)))
            {
                Ajouter(CodesDefautCoherence.Cardinalite, TypeElementModele.Patte, p.Id, NomPatte(a, p),
                    $"La cardinalité minimale de la patte {NomPatte(a, p)} vaut {p.CardMin} : 0 ou 1 attendu.");
            }

            if (pattes.Count == 2 && pattes.All(p => p is { CardMin: 1, CardMax: CardinaliteMax.Un }))
            {
                Ajouter(CodesDefautCoherence.Cardinalite, TypeElementModele.Association, a.Id, a.NomTechnique,
                    $"L'association {a.NomTechnique} est (1,1)—(1,1) : chaque côté exigerait l'autre, une des pattes doit être (0,1) ou (x,N).");
            }

            DeriverCles(a, pattes);
        }
    }

    /// <summary>FK d'une binaire (R2, R5, R7) ou table d'association (R3, R4, R6) ; note les entités référencées.</summary>
    private void DeriverCles(Association a, List<Patte> pattes)
    {
        if (pattes.Any(p => !_parId.ContainsKey(p.EntiteId)))
        {
            return;
        }

        if (pattes.Count > 2 || a.Attributs.Count > 0 || pattes.All(p => p.CardMax == CardinaliteMax.N))
        {
            var premiere = _parId[pattes[0].EntiteId];
            var colonnes = Techniques(avecAudit: true, avecSuppression: true);
            colonnes.AddRange(pattes.Select(p => (ColonneFk(p), (TypeElementModele?)TypeElementModele.Patte, p.Id, NomPatte(a, p))));
            colonnes.AddRange(ColonnesAttributs(a.Attributs));
            _tables.Add((Schema(premiere), a.NomTechnique, TypeElementModele.Association, a.Id, a.NomTechnique, colonnes));
            _referencees.UnionWith(pattes.Select(p => p.EntiteId));
            return;
        }

        var maxUn = pattes.Where(p => p.CardMax == CardinaliteMax.Un).ToList();
        var porteuse = maxUn.Count == 1 ? maxUn[0] : maxUn.Count(p => p.CardMin == 1) == 1 ? maxUn.Single(p => p.CardMin == 1) : pattes[1];
        var referencee = pattes.Single(p => p != porteuse);
        _referencees.Add(referencee.EntiteId);
        if (!_clesEtrangeres.TryGetValue(porteuse.EntiteId, out var cles))
        {
            _clesEtrangeres[porteuse.EntiteId] = cles = [];
        }

        cles.Add((ColonneFk(referencee), TypeElementModele.Patte, referencee.Id, NomPatte(a, referencee)));
    }

    private void ControlerEntites()
    {
        foreach (var e in EntitesSaines)
        {
            var lignee = Lignee(e);
            if (lignee.Count == 1 && !e.Attributs.Any(a => a.EstIdentifiant))
            {
                Ajouter(CodesDefautCoherence.EntiteSansIdentifiant, TypeElementModele.Entite, e.Id, e.NomTechnique,
                    $"L'entité {e.NomTechnique} n'a aucun attribut identifiant.");
            }

            var libelleRequis = e.Stereotype == Stereotype.Referentiel || _referencees.Contains(e.Id);
            if (libelleRequis && !lignee.Any(x => x.AttributLibelleId is { } l && x.Attributs.Any(a => a.Id == l)))
            {
                Ajouter(CodesDefautCoherence.LibelleAbsent, TypeElementModele.Entite, e.Id, e.NomTechnique,
                    $"L'entité {e.NomTechnique} est proposée en liste (référentiel ou référencée) mais n'a pas d'attribut libellé.",
                    GraviteDefaut.Avertissement);
            }
        }
    }

    private void ControlerNoms()
    {
        var entitesTables = new List<(string Schema, string Nom, TypeElementModele Type, Guid Id, string Element, List<ColonneDerivee> Colonnes)>();
        var saines = EntitesSaines.ToList();
        foreach (var e in saines)
        {
            var lignee = Lignee(e);
            var racine = lignee[^1];
            var strategie = racine.StrategieHeritage ?? StrategieHeritage.Tph;
            if ((strategie == StrategieHeritage.Tph && racine != e) || (strategie == StrategieHeritage.Tpc && e.EstAbstraite))
            {
                continue;
            }

            IEnumerable<Entite> contributrices = strategie switch
            {
                StrategieHeritage.Tph => saines.Where(x => Lignee(x)[^1] == e),
                StrategieHeritage.Tpc => Enumerable.Reverse(lignee),
                _ => [e],
            };
            var colonnes = Techniques(e.AvecAudit, e.AvecSuppressionLogique);
            foreach (var x in contributrices)
            {
                colonnes.AddRange(ColonnesAttributs(x.Attributs.Where(a => !(a is { NomTechnique: "id", EstIdentifiant: true, TypeLogique: TypeLogique.Uuid }))));
                colonnes.AddRange(_clesEtrangeres.GetValueOrDefault(x.Id) ?? []);
            }

            entitesTables.Add((Schema(e), e.NomTechnique, TypeElementModele.Entite, e.Id, e.NomTechnique, colonnes));
        }

        foreach (var groupe in entitesTables.Concat(_tables).GroupBy(t => (t.Schema, t.Nom)))
        {
            var premiere = groupe.First();
            foreach (var t in groupe.Skip(1))
            {
                Ajouter(CodesDefautCoherence.ConflitTable, t.Type, t.Id, t.Element,
                    $"La table {t.Schema}.{t.Nom} générée pour {t.Element} est déjà générée pour {premiere.Element}.");
            }
        }

        foreach (var t in entitesTables.Concat(_tables))
        {
            foreach (var groupe in t.Colonnes.GroupBy(c => c.Nom, StringComparer.Ordinal))
            {
                var premiere = groupe.First();
                foreach (var c in groupe.Skip(1).Where(c => c.Type is not null))
                {
                    Ajouter(CodesDefautCoherence.ConflitColonne, c.Type!.Value, c.Id, c.Element,
                        $"La colonne {c.Nom} de la table {t.Schema}.{t.Nom}, générée pour {c.Element}, est déjà "
                        + (premiere.Type is null ? "une colonne technique." : $"générée pour {premiere.Element}."));
                }
            }
        }
    }

    private void ControlerEnumerations(ModeleDomaine modele)
    {
        foreach (var e in modele.Modules.SelectMany(m => m.Enumerations).Where(e => e.ValeurEnumerations.Count == 0))
        {
            Ajouter(CodesDefautCoherence.EnumerationVide, TypeElementModele.Enumeration, e.Id, e.NomTechnique,
                $"L'énumération {e.NomTechnique} n'a aucune valeur.");
        }
    }

    private static List<ColonneDerivee> Techniques(bool avecAudit, bool avecSuppression) =>
        [.. ColonnesSysteme.Concat(avecAudit ? ColonnesAudit : []).Concat(avecSuppression ? ColonnesSuppression : [])
            .Select(n => (n, (TypeElementModele?)null, Guid.Empty, n))];

    private static IEnumerable<ColonneDerivee> ColonnesAttributs(IEnumerable<Attribut> attributs) =>
        attributs.Where(a => !a.EstCalcule).OrderBy(a => a.Ordre).ThenBy(a => a.NomTechnique, StringComparer.Ordinal).ThenBy(a => a.Id)
            .Select(a => (a.NomTechnique, (TypeElementModele?)TypeElementModele.Attribut, a.Id, a.NomTechnique));

    private string Schema(Entite e) => _modules.TryGetValue(e.ModuleId, out var m) ? m.SchemaBd : "";

    private string ColonneFk(Patte p) => (p.Role ?? _parId[p.EntiteId].NomTechnique) + "_id";

    private string NomPatte(Association a, Patte p) =>
        $"{a.NomTechnique}.{p.Role ?? (_parId.TryGetValue(p.EntiteId, out var e) ? e.NomTechnique : p.EntiteId.ToString())}";
}
