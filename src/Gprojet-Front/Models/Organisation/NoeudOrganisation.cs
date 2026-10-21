using Gprojet.Backend.Contracts.Organisation;

namespace Gprojet.Front.Models.Organisation;

/// <summary>Nœud de l'arbre d'affichage, construit à partir de la liste à plat de l'API.</summary>
public sealed class NoeudOrganisation(EntiteOrganisationnelleDto entite)
{
    public EntiteOrganisationnelleDto Entite { get; } = entite;

    public int Profondeur { get; private set; }

    public List<NoeudOrganisation> Enfants { get; } = [];

    /// <summary>Une entité dont le parent est absent de la liste (hors périmètre) devient une racine. L'ordre de la liste (par chemin) est conservé.</summary>
    public static IReadOnlyList<NoeudOrganisation> Construire(IEnumerable<EntiteOrganisationnelleDto> entites)
    {
        var noeuds = entites.ToDictionary(e => e.Id, e => new NoeudOrganisation(e));
        List<NoeudOrganisation> racines = [];
        foreach (var n in noeuds.Values)
        {
            if (n.Entite.ParentId is { } p && noeuds.TryGetValue(p, out var parent))
            {
                parent.Enfants.Add(n);
            }
            else
            {
                racines.Add(n);
            }
        }

        racines.ForEach(r => r.PoserProfondeur(0));
        return racines;
    }

    /// <summary>Le nœud et tous ses descendants, en profondeur d'abord.</summary>
    public IEnumerable<NoeudOrganisation> Parcourir() => Enfants.SelectMany(e => e.Parcourir()).Prepend(this);

    private void PoserProfondeur(int profondeur)
    {
        Profondeur = profondeur;
        Enfants.ForEach(e => e.PoserProfondeur(profondeur + 1));
    }
}
