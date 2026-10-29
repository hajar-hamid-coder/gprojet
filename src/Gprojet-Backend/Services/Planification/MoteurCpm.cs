using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Planification;

namespace Gprojet.Backend.Services.Planification;

/// <summary>
/// Méthode du chemin critique, composant pur (aucune dépendance, aucune date : des index de jours ouvrés, voir <see cref="ActiviteCpm"/>).
/// Tri topologique de Kahn puis passes avant et arrière, O(N + E) hors parcours des jours d'une activité. Liens (S = successeur,
/// P = prédécesseur, L = délai) — passe avant : FD début(S) ≥ fin(P) + L ; DD début(S) ≥ début(P) + L ; FF fin(S) ≥ fin(P) + L ;
/// DF fin(S) ≥ début(P) + L ; tout début ≥ 0 (début du projet), sauf date réelle imposée. Passe arrière, symétrique : FD fin(P) ≤
/// début tard(S) − L ; DD début(P) ≤ début tard(S) − L ; FF fin(P) ≤ fin tard(S) − L ; DF début(P) ≤ fin tard(S) − L ; toute fin ≤ fin
/// du projet. Marge totale = début tard − début tôt ; marge libre = plus petit jeu du lien vers un successeur (à défaut, jusqu'à la fin
/// du projet), bornée par [0, marge totale] ; critique = marge totale ≤ 0.
/// </summary>
internal static class MoteurCpm
{
    /// <exception cref="RegleMetierException">Le réseau contient un cycle.</exception>
    public static ResultatCpm Calculer(IReadOnlyList<ActiviteCpm> activites, IReadOnlyList<LienCpm> liens)
    {
        var n = activites.Count;
        var rang = new Dictionary<Guid, int>(n);
        for (var i = 0; i < n; i++)
        {
            rang.Add(activites[i].Id, i);
        }

        var entrants = new List<(int Autre, LienCpm Lien)>[n];
        var sortants = new List<(int Autre, LienCpm Lien)>[n];
        for (var i = 0; i < n; i++)
        {
            entrants[i] = [];
            sortants[i] = [];
        }

        foreach (var lien in liens)
        {
            var p = rang[lien.Predecesseur];
            var s = rang[lien.Successeur];
            sortants[p].Add((s, lien));
            entrants[s].Add((p, lien));
        }

        var ordre = TriTopologique(entrants, sortants);
        var es = new int[n];
        var ef = new int[n];
        foreach (var v in ordre)
        {
            (es[v], ef[v]) = PasseAvant(activites[v], entrants[v], es, ef);
        }

        var finProjet = n == 0 ? 0 : ef.Max();
        var ls = new int[n];
        var lf = new int[n];
        for (var k = n - 1; k >= 0; k--)
        {
            var v = ordre[k];
            (ls[v], lf[v]) = PasseArriere(activites[v], sortants[v], ls, lf, finProjet, ef[v] - es[v]);
        }

        var resultats = new Dictionary<Guid, ResultatActiviteCpm>(n);
        for (var v = 0; v < n; v++)
        {
            var totale = ls[v] - es[v];
            var libre = sortants[v].Count == 0 ? finProjet - ef[v] : sortants[v].Min(s => Jeu(s.Lien, es[v], ef[v], es[s.Autre], ef[s.Autre]));
            resultats.Add(activites[v].Id, new ResultatActiviteCpm(activites[v].Id, es[v], ef[v], ls[v], lf[v], totale,
                Math.Clamp(libre, 0, Math.Max(totale, 0)), totale <= 0));
        }

        return new ResultatCpm(resultats, finProjet);
    }

    private static List<int> TriTopologique(List<(int Autre, LienCpm Lien)>[] entrants, List<(int Autre, LienCpm Lien)>[] sortants)
    {
        var degre = entrants.Select(e => e.Count).ToArray();
        var file = new Queue<int>(Enumerable.Range(0, degre.Length).Where(i => degre[i] == 0));
        var ordre = new List<int>(degre.Length);
        while (file.Count > 0)
        {
            var v = file.Dequeue();
            ordre.Add(v);
            foreach (var (s, _) in sortants[v])
            {
                if (--degre[s] == 0)
                {
                    file.Enqueue(s);
                }
            }
        }

        return ordre.Count == degre.Length ? ordre : throw new RegleMetierException("Le réseau de dépendances contient un cycle : le planning ne peut pas être calculé.");
    }

    private static (int Debut, int Fin) PasseAvant(ActiviteCpm a, List<(int Autre, LienCpm Lien)> entrants, int[] es, int[] ef)
    {
        if (a.DebutImpose is { } impose)
        {
            return (impose, a.FinImposee ?? a.Fin(impose));
        }

        var debutMin = 0;
        var finMin = int.MinValue;
        foreach (var (p, lien) in entrants)
        {
            switch (lien.Type)
            {
                case TypeLienDependance.FinDebut: debutMin = Math.Max(debutMin, ef[p] + lien.Delai); break;
                case TypeLienDependance.DebutDebut: debutMin = Math.Max(debutMin, es[p] + lien.Delai); break;
                case TypeLienDependance.FinFin: finMin = Math.Max(finMin, ef[p] + lien.Delai); break;
                default: finMin = Math.Max(finMin, es[p] + lien.Delai); break;
            }
        }

        var debut = a.PremierJour(finMin == int.MinValue ? debutMin : Math.Max(debutMin, a.Debut(finMin)));
        while (a.Fin(debut) < finMin) // demi-journées : le début déduit de la fin peut la manquer d'une fraction de jour
        {
            debut = a.PremierJour(debut + 1);
        }

        return (debut, a.Fin(debut));
    }

    private static (int Debut, int Fin) PasseArriere(ActiviteCpm a, List<(int Autre, LienCpm Lien)> sortants, int[] ls, int[] lf, int finProjet, int duree)
    {
        var finMax = finProjet;
        var debutMax = int.MaxValue;
        foreach (var (s, lien) in sortants)
        {
            switch (lien.Type)
            {
                case TypeLienDependance.FinDebut: finMax = Math.Min(finMax, ls[s] - lien.Delai); break;
                case TypeLienDependance.DebutDebut: debutMax = Math.Min(debutMax, ls[s] - lien.Delai); break;
                case TypeLienDependance.FinFin: finMax = Math.Min(finMax, lf[s] - lien.Delai); break;
                default: debutMax = Math.Min(debutMax, lf[s] - lien.Delai); break;
            }
        }

        if (a.FinImposee is not null && a.DebutImpose is not null)
        {
            var fin = Math.Min(finMax, debutMax == int.MaxValue ? finMax : debutMax + duree);
            return (fin - duree, fin);
        }

        var finTard = finMax;
        if (debutMax < a.Debut(finTard))
        {
            finTard = Math.Min(finTard, a.Fin(debutMax));
        }

        var debutTard = a.Debut(finTard);
        while (debutTard > debutMax)
        {
            debutTard = a.Debut(--finTard);
        }

        return (debutTard, finTard);
    }

    /// <summary>Jeu du lien : de combien le prédécesseur peut glisser sans retarder le début au plus tôt du successeur.</summary>
    private static int Jeu(LienCpm lien, int esP, int efP, int esS, int efS) => lien.Type switch
    {
        TypeLienDependance.FinDebut => esS - lien.Delai - efP,
        TypeLienDependance.DebutDebut => esS - lien.Delai - esP,
        TypeLienDependance.FinFin => efS - lien.Delai - efP,
        _ => efS - lien.Delai - esP,
    };
}
