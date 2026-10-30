using Gprojet.Backend.Entities.Modelisation;

namespace Gprojet.Backend.Services.Modelisation;

/// <summary>
/// Contrôle de cohérence d'un modèle chargé en entier (modules → entités → attributs, modules → énumérations → valeurs,
/// associations → pattes et attributs), composant pur. Règles :
/// <list type="number">
/// <item>Entité sans identifiant : une entité ENTITE / REFERENTIEL racine de sa hiérarchie (les sous-entités héritent) sans attribut <c>est_identifiant</c>.</item>
/// <item>Association incomplète : moins de 2 pattes.</item>
/// <item>Cardinalités : <c>card_min</c> hors {0, 1} ; binaire (1,1)—(1,1), irréalisable (deux FK NOT NULL croisées).</item>
/// <item>Héritage cyclique, de longueur quelconque (un défaut par cycle, sur son membre de plus petit nom) ; les entités du cycle sont exclues des autres règles.</item>
/// <item>Noms en conflit, sur le MLD de <see cref="TransformationMcdMld"/> (seule dérivation des noms, R1-R10) : deux sources → même table <c>schema.nom</c> ;
/// deux colonnes de même nom dans une table (colonnes techniques et système PostgreSQL, attributs non calculés, FK dérivées des pattes).</item>
/// <item>Libellé absent : une entité REFERENTIEL, ou référencée par une FK ou une table d'association (liste déroulante <c>{X}Libelle</c>), sans attribut libellé (hérité accepté).</item>
/// <item>Énumération sans valeur.</item>
/// </list>
/// </summary>
internal sealed class ControleCoherence
{
    /// <summary>Colonnes système PostgreSQL de toute table (hors MLD) : un attribut ne peut pas porter ces noms.</summary>
    private static readonly string[] ColonnesSysteme = ["tableoid", "xmin", "cmin", "xmax", "cmax", "ctid"];

    private readonly List<Entite> _entites;
    private readonly Dictionary<Guid, Entite> _parId;
    private readonly List<Association> _associations;
    private readonly List<DefautCoherence> _defauts = [];
    private readonly HashSet<Guid> _cycliques = [];
    private readonly HashSet<Guid> _referencees = [];
    private readonly Dictionary<Guid, (Association Association, Patte Patte)> _pattes = [];
    private readonly ModeleDomaine _modele;
    private IReadOnlyList<TableCalculee> _tables = [];

    private ControleCoherence(ModeleDomaine modele)
    {
        _entites = [.. modele.Modules.OrderBy(m => m.Ordre).ThenBy(m => m.Code, StringComparer.Ordinal).ThenBy(m => m.Id)
            .SelectMany(m => m.Entites.OrderBy(e => e.NomTechnique, StringComparer.Ordinal).ThenBy(e => e.Id))];
        _parId = _entites.ToDictionary(e => e.Id);
        _associations = [.. modele.Associations.OrderBy(a => a.NomTechnique, StringComparer.Ordinal).ThenBy(a => a.Id)];
        _modele = modele;
        foreach (var a in _associations)
        {
            foreach (var p in a.Pattes)
            {
                _pattes[p.Id] = (a, p);
            }
        }
    }

    /// <summary>Défauts du modèle, triés par gravité, code, nom technique puis identifiant de l'élément.</summary>
    public static IReadOnlyList<DefautCoherence> Controler(ModeleDomaine modele)
    {
        ArgumentNullException.ThrowIfNull(modele);
        var c = new ControleCoherence(modele);
        c.ControlerHeritage();
        c.ControlerAssociations();
        c.Transformer();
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
        }
    }

    /// <summary>MLD dérivé hors entités d'un cycle d'héritage ; entités référencées par une FK (liste déroulante).</summary>
    private void Transformer()
    {
        _tables = TransformationMcdMld.Calculer(_modele, exclues: _cycliques);
        _referencees.UnionWith(_tables.SelectMany(t => t.Colonnes)
            .Select(c => c.PatteSourceId is { } p && _pattes.TryGetValue(p, out var x) ? x.Patte.EntiteId : Guid.Empty));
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
        foreach (var groupe in _tables.GroupBy(t => (t.Schema, t.Nom)))
        {
            var premiere = groupe.First().Nom;
            foreach (var t in groupe.Skip(1))
            {
                var (type, id) = (t.EntiteSourceId is not null ? TypeElementModele.Entite : TypeElementModele.Association, t.EntiteSourceId ?? t.AssociationSourceId!.Value);
                Ajouter(CodesDefautCoherence.ConflitTable, type, id, t.Nom,
                    $"La table {t.Schema}.{t.Nom} générée pour {t.Nom} est déjà générée pour {premiere}.");
            }
        }

        foreach (var t in _tables)
        {
            var colonnes = ColonnesSysteme.Select(n => (Nom: n, Type: (TypeElementModele?)null, Id: Guid.Empty, Element: n))
                .Concat(t.Colonnes.Select(Source));
            foreach (var groupe in colonnes.GroupBy(c => c.Nom, StringComparer.Ordinal))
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

    /// <summary>Élément source d'une colonne : attribut, patte (FK) ou aucun (colonne technique).</summary>
    private (string Nom, TypeElementModele? Type, Guid Id, string Element) Source(ColonneCalculee c) =>
        c.AttributSourceId is { } a ? (c.Nom, TypeElementModele.Attribut, a, c.Nom)
        : c.PatteSourceId is { } p && _pattes.TryGetValue(p, out var x) ? (c.Nom, TypeElementModele.Patte, p, NomPatte(x.Association, x.Patte))
        : (c.Nom, null, Guid.Empty, c.Nom);

    private void ControlerEnumerations(ModeleDomaine modele)
    {
        foreach (var e in modele.Modules.SelectMany(m => m.Enumerations).Where(e => e.ValeurEnumerations.Count == 0))
        {
            Ajouter(CodesDefautCoherence.EnumerationVide, TypeElementModele.Enumeration, e.Id, e.NomTechnique,
                $"L'énumération {e.NomTechnique} n'a aucune valeur.");
        }
    }

    private string NomPatte(Association a, Patte p) =>
        $"{a.NomTechnique}.{p.Role ?? (_parId.TryGetValue(p.EntiteId, out var e) ? e.NomTechnique : p.EntiteId.ToString())}";
}
