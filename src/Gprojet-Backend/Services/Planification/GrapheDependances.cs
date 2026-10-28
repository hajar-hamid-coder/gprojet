namespace Gprojet.Backend.Services.Planification;

/// <summary>Graphe orienté des dépendances d'un projet (arc = prédécesseur → successeur).</summary>
internal static class GrapheDependances
{
    /// <summary>
    /// Cycle que fermerait l'ajout de l'arc <paramref name="predecesseur"/> → <paramref name="successeur"/> : chemin
    /// [prédécesseur, successeur, …, prédécesseur], ou null si l'arc est sûr. Parcours en profondeur itératif depuis le successeur.
    /// </summary>
    public static IReadOnlyList<Guid>? CycleCree(IEnumerable<(Guid Predecesseur, Guid Successeur)> arcs, Guid predecesseur, Guid successeur)
    {
        if (predecesseur == successeur)
        {
            return [predecesseur, predecesseur];
        }

        var suivants = arcs.ToLookup(a => a.Predecesseur, a => a.Successeur);
        var parent = new Dictionary<Guid, Guid> { [successeur] = successeur };
        var pile = new Stack<Guid>([successeur]);
        while (pile.Count > 0)
        {
            var noeud = pile.Pop();
            if (noeud == predecesseur)
            {
                var chemin = new List<Guid> { predecesseur };
                for (var n = predecesseur; n != successeur; n = parent[n])
                {
                    chemin.Add(parent[n]);
                }

                chemin.Add(predecesseur);
                chemin.Reverse();
                return chemin;
            }

            foreach (var s in suivants[noeud].Where(s => parent.TryAdd(s, noeud)))
            {
                pile.Push(s);
            }
        }

        return null;
    }
}
