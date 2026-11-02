using System.Globalization;
using Gprojet.Backend.Contracts.Modelisation;

namespace Gprojet.Front.Models.Modelisation;

/// <summary>
/// Diagramme chargé avec la part du modèle sémantique qu'il montre. Calcule ce que le canevas dessine (nœuds, liens et libellés de
/// cardinalité en notation Merise pour le MCD, UML pour les classes) : le module JS ne fait que tracer.
/// Un élément dont l'entité ou l'association a été supprimée du modèle est ignoré.
/// </summary>
public sealed record VueDiagramme(
    DiagrammeDto Diagramme,
    IReadOnlyList<ModuleDto> Modules,
    IReadOnlyList<EntiteDto> Entites,
    IReadOnlyList<AssociationDto> Associations,
    IReadOnlyDictionary<Guid, IReadOnlyList<AttributDto>> Attributs)
{
    public bool EstMcd => Diagramme.Type == TypeDiagrammeDto.Mcd;

    public EntiteDto? Entite(Guid id) => Entites.FirstOrDefault(e => e.Id == id);

    /// <summary>Entités placées, par nom.</summary>
    public IReadOnlyList<(ElementDiagrammeDto Element, EntiteDto Entite)> EntitesPlacees() =>
        [.. Diagramme.Elements.Where(e => e.TypeElement == TypeElementDiagrammeDto.Entite)
            .Select(e => (Element: e, Entite: Entite(e.ElementId)))
            .Where(x => x.Entite is not null)
            .Select(x => (x.Element, x.Entite!))
            .OrderBy(x => x.Item2.Nom, StringComparer.CurrentCulture)];

    public IReadOnlyList<EntiteDto> EntitesNonPlacees()
    {
        var placees = EntitesPlacees().Select(x => x.Entite.Id).ToHashSet();
        return [.. Entites.Where(e => !placees.Contains(e.Id)).OrderBy(e => e.Nom, StringComparer.CurrentCulture)];
    }

    /// <summary>Associations dont toutes les entités sont placées (celles que le diagramme montre), par nom.</summary>
    public IReadOnlyList<AssociationDto> AssociationsVisibles()
    {
        var placees = EntitesPlacees().Select(x => x.Entite.Id).ToHashSet();
        return [.. Associations.Where(a => a.Pattes.Count > 0 && a.Pattes.All(p => placees.Contains(p.EntiteId))).OrderBy(a => a.Nom, StringComparer.CurrentCulture)];
    }

    /// <summary>Entité désignée par un élément du diagramme (nœud cliqué), null si l'élément n'est pas une entité.</summary>
    public Guid? EntiteDeElement(Guid elementId) =>
        Diagramme.Elements.FirstOrDefault(e => e.Id == elementId && e.TypeElement == TypeElementDiagrammeDto.Entite)?.ElementId;

    public ElementDiagrammeDto? Element(Guid elementId) => Diagramme.Elements.FirstOrDefault(e => e.Id == elementId);

    public IReadOnlyList<NoeudDiagramme> Noeuds()
    {
        var noeuds = EntitesPlacees().Select(x => new NoeudDiagramme(x.Element.Id.ToString(), LibelleEntite(x.Entite), x.Element.X, x.Element.Y, NoeudDiagramme.FormeEntite)).ToList();
        foreach (var (element, association) in AssociationsEnNoeud())
        {
            noeuds.Add(new NoeudDiagramme(element.Id.ToString(), association.Nom, element.X, element.Y, NoeudDiagramme.FormeAssociation));
        }

        return noeuds;
    }

    public IReadOnlyList<LienDiagramme> Liens()
    {
        var noeudDe = EntitesPlacees().ToDictionary(x => x.Entite.Id, x => x.Element.Id.ToString());
        var liens = new List<LienDiagramme>();
        var enNoeud = AssociationsEnNoeud().ToDictionary(x => x.Association.Id, x => x.Element.Id.ToString());
        foreach (var a in AssociationsVisibles())
        {
            if (enNoeud.TryGetValue(a.Id, out var noeud))
            {
                // Association dessinée comme un nœud (ovale Merise ou n-aire) : une patte = un trait entité - association.
                liens.AddRange(a.Pattes.Select(p => new LienDiagramme($"{a.Id}-{p.Id}", noeudDe[p.EntiteId], noeud, p.Role, Cardinalite(p), null, false)));
            }
            else if (a.Pattes.Count == 2)
            {
                var (p1, p2) = (a.Pattes[0], a.Pattes[1]);
                // Merise : la cardinalité est portée près de l'entité qu'elle décrit ; UML : la multiplicité est portée à l'autre bout.
                var (pres1, pres2) = EstMcd ? (Cardinalite(p1), Cardinalite(p2)) : (Cardinalite(p2), Cardinalite(p1));
                liens.Add(new LienDiagramme(a.Id.ToString(), noeudDe[p1.EntiteId], noeudDe[p2.EntiteId], a.Nom, pres1, pres2, false));
            }
        }

        liens.AddRange(EntitesPlacees()
            .Where(x => x.Entite.EntiteParentId is { } parent && noeudDe.ContainsKey(parent))
            .Select(x => new LienDiagramme($"h-{x.Entite.Id}", noeudDe[x.Entite.Id], noeudDe[x.Entite.EntiteParentId!.Value], null, null, null, true)));
        return liens;
    }

    /// <summary>Cardinalité d'une patte : « 0,N » (Merise) ou « 0..* » (UML).</summary>
    public string Cardinalite(PatteDto p) => EstMcd
        ? $"{p.CardMin},{(p.CardMax == CardinaliteMaxDto.N ? "N" : "1")}"
        : (p.CardMin, p.CardMax) switch
        {
            (0, CardinaliteMaxDto.N) => "0..*",
            (_, CardinaliteMaxDto.N) => "1..*",
            (0, _) => "0..1",
            _ => "1",
        };

    private IEnumerable<(ElementDiagrammeDto Element, AssociationDto Association)> AssociationsEnNoeud()
    {
        var visibles = AssociationsVisibles().ToDictionary(a => a.Id);
        return Diagramme.Elements
            .Where(e => e.TypeElement == TypeElementDiagrammeDto.Association && visibles.ContainsKey(e.ElementId))
            .Select(e => (e, visibles[e.ElementId]))
            .Where(x => EstMcd || x.Item2.Pattes.Count != 2);
    }

    private string LibelleEntite(EntiteDto e)
    {
        var attributs = Attributs.TryGetValue(e.Id, out var liste) ? liste : [];
        // Identifiant préfixé de « # » (le soulignement Merise n'existe pas dans un libellé de canevas).
        var lignes = attributs.OrderBy(a => a.Ordre).ThenBy(a => a.NomTechnique, StringComparer.Ordinal)
            .Select(a => EstMcd
                ? (a.EstIdentifiant ? "# " : "") + a.NomTechnique
                : $"{(a.EstIdentifiant ? "# " : "")}{a.NomTechnique} : {a.TypeLogique.ToString().ToLower(CultureInfo.InvariantCulture)}");
        var titre = e.EstAbstraite && !EstMcd ? $"«abstract» {e.Nom}" : e.Nom;
        return string.Join('\n', new[] { titre, attributs.Count == 0 ? "" : "—" }.Where(l => l.Length > 0).Concat(lignes));
    }
}
