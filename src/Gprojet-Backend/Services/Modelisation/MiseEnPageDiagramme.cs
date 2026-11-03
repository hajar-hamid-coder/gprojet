using System.Globalization;
using Gprojet.Backend.Entities.Modelisation;

namespace Gprojet.Backend.Services.Modelisation;

/// <summary>
/// Mise en page serveur d'un diagramme MCD / classes (mêmes règles que le canevas de l'éditeur) : nœuds aux positions enregistrées, cardinalités en notation
/// Merise (MCD) ou UML (classes), associations en nœud (MCD, n-aires) ou en trait, héritage. Un élément dont l'entité a été supprimée est ignoré.
/// </summary>
public static class MiseEnPageDiagramme
{
    public static SchemaDiagramme Calculer(Diagramme diagramme, ModeleDomaine modele)
    {
        var mcd = diagramme.Type == TypeDiagramme.Mcd;
        var entites = modele.Modules.SelectMany(m => m.Entites).ToDictionary(e => e.Id);
        var associations = modele.Associations.ToDictionary(a => a.Id);
        var noeuds = new List<NoeudSchema>();
        var noeudDe = new Dictionary<Guid, int>();

        foreach (var el in diagramme.ElementDiagrammes.Where(e => e.TypeElement == TypeElementDiagramme.Entite && entites.ContainsKey(e.ElementId))
                     .OrderBy(e => entites[e.ElementId].Nom, StringComparer.Ordinal).ThenBy(e => e.Id))
        {
            var texte = LignesEntite(entites[el.ElementId], mcd);
            noeudDe[el.ElementId] = noeuds.Count;
            noeuds.Add(new NoeudSchema(texte, (double)el.X, (double)el.Y, Largeur(texte), Math.Max(48, texte.Count * 15 + 22), false));
        }

        var visibles = associations.Values.Where(a => a.Pattes.Count > 0 && a.Pattes.All(p => noeudDe.ContainsKey(p.EntiteId))).OrderBy(a => a.Nom, StringComparer.Ordinal).ToList();
        var enNoeud = new Dictionary<Guid, int>();
        foreach (var el in diagramme.ElementDiagrammes.Where(e => e.TypeElement == TypeElementDiagramme.Association).OrderBy(e => e.Id))
        {
            if (visibles.FirstOrDefault(a => a.Id == el.ElementId) is { } a && (mcd || a.Pattes.Count != 2))
            {
                enNoeud[a.Id] = noeuds.Count;
                noeuds.Add(new NoeudSchema([a.Nom], (double)el.X, (double)el.Y, Largeur([a.Nom]), 44, true));
            }
        }

        var liens = new List<LienSchema>();
        foreach (var a in visibles)
        {
            var pattes = a.Pattes.OrderBy(p => p.Ordre).ThenBy(p => p.Id).ToList();
            if (enNoeud.TryGetValue(a.Id, out var noeud))
            {
                liens.AddRange(pattes.Select(p => new LienSchema(noeudDe[p.EntiteId], noeud, p.Role, Cardinalite(p, mcd), null, false)));
            }
            else if (pattes.Count == 2)
            {
                var (p1, p2) = (pattes[0], pattes[1]);
                var (pres1, pres2) = mcd ? (Cardinalite(p1, mcd), Cardinalite(p2, mcd)) : (Cardinalite(p2, mcd), Cardinalite(p1, mcd));
                liens.Add(new LienSchema(noeudDe[p1.EntiteId], noeudDe[p2.EntiteId], a.Nom, pres1, pres2, false));
            }
        }

        foreach (var (id, noeud) in noeudDe.OrderBy(x => x.Value))
        {
            if (entites[id].EntiteParentId is { } parent && noeudDe.TryGetValue(parent, out var p))
            {
                liens.Add(new LienSchema(noeud, p, null, null, null, true));
            }
        }

        return new SchemaDiagramme(diagramme.Nom, noeuds, liens);
    }

    private static double Largeur(IReadOnlyList<string> lignes) => Math.Max(140, lignes.Max(l => l.Length) * 7 + 28);

    private static string Cardinalite(Patte p, bool mcd) => mcd
        ? $"{p.CardMin},{(p.CardMax == CardinaliteMax.N ? "N" : "1")}"
        : (p.CardMin, p.CardMax) switch
        {
            (0, CardinaliteMax.N) => "0..*",
            (_, CardinaliteMax.N) => "1..*",
            (0, _) => "0..1",
            _ => "1",
        };

    private static List<string> LignesEntite(Entite e, bool mcd)
    {
        var attributs = e.Attributs.OrderBy(a => a.Ordre).ThenBy(a => a.NomTechnique, StringComparer.Ordinal).ToList();
        var lignes = new List<string> { e.EstAbstraite && !mcd ? $"«abstract» {e.Nom}" : e.Nom };
        if (attributs.Count > 0)
        {
            lignes.Add("—");
        }

        lignes.AddRange(attributs.Select(a => mcd
            ? (a.EstIdentifiant ? "# " : "") + a.NomTechnique
            : $"{(a.EstIdentifiant ? "# " : "")}{a.NomTechnique} : {a.TypeLogique.ToString().ToLower(CultureInfo.InvariantCulture)}"));
        return lignes;
    }
}
