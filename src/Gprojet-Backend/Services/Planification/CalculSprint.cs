using Gprojet.Backend.Entities.Planification;

namespace Gprojet.Backend.Services.Planification;

/// <summary>
/// Calculs purs du mode Scrum. Capacité = somme des disponibilités (jours-homme) ; disponibilité par défaut = jours ouvrés du sprint moins les
/// absences ouvrées (0,5 par jour de demi-journée) ; suivi = pour chaque jour ouvré, les points des tickets embarqués ce jour-là répartis selon la
/// catégorie de statut qu'ils avaient à la fin du jour (burndown = à faire + en cours, burnup = terminé, flux cumulé = les trois bandes) ;
/// ligne idéale = périmètre initial (tickets embarqués au plus tard le premier jour) qui décroît linéairement jusqu'à 0 le dernier jour ouvré ;
/// vélocité = moyenne des points terminés des trois derniers sprints clôturés.
/// </summary>
public static class CalculSprint
{
    public static decimal Capacite(IEnumerable<decimal> disponibilitesJh) => disponibilitesJh.Sum();

    public static decimal DisponibiliteParDefaut(IReadOnlyList<DateOnly> joursOuvres, IEnumerable<(DateOnly Debut, DateOnly Fin, bool DemiJournee)> absences)
    {
        var absent = new Dictionary<DateOnly, decimal>();
        foreach (var (debut, fin, demi) in absences)
        {
            foreach (var jour in joursOuvres.Where(j => j >= debut && j <= fin))
            {
                absent[jour] = Math.Max(absent.GetValueOrDefault(jour), demi ? 0.5m : 1m);
            }
        }

        return Math.Max(joursOuvres.Count - absent.Values.Sum(), 0m);
    }

    public static IReadOnlyList<JourSprint> Suivre(IReadOnlyList<DateOnly> joursOuvres, IReadOnlyList<TicketSprintHistorique> tickets, DateOnly aujourdhui)
    {
        var initial = joursOuvres.Count == 0 ? 0m : tickets.Where(t => t.AjouteLe <= joursOuvres[0]).Sum(t => t.Points);
        var resultat = new List<JourSprint>(joursOuvres.Count);
        for (var i = 0; i < joursOuvres.Count; i++)
        {
            var jour = joursOuvres[i];
            var ideal = joursOuvres.Count == 1 ? 0m : Math.Round(initial * (joursOuvres.Count - 1 - i) / (joursOuvres.Count - 1), 2, MidpointRounding.AwayFromZero);
            if (jour > aujourdhui)
            {
                resultat.Add(new JourSprint(jour, ideal, null, null, null, null));
                continue;
            }

            decimal faire = 0m, cours = 0m, fini = 0m;
            foreach (var t in tickets.Where(t => t.AjouteLe <= jour))
            {
                switch (Categorie(t, jour))
                {
                    case CategorieStatut.Termine: fini += t.Points; break;
                    case CategorieStatut.EnCours: cours += t.Points; break;
                    default: faire += t.Points; break;
                }
            }

            resultat.Add(new JourSprint(jour, ideal, faire + cours + fini, faire, cours, fini));
        }

        return resultat;
    }

    public static decimal Velocite(IEnumerable<decimal> pointsTerminesParSprintCloture) =>
        pointsTerminesParSprintCloture.TakeLast(3) is { } derniers && derniers.Any() ? Math.Round(derniers.Average(), 1, MidpointRounding.AwayFromZero) : 0m;

    private static CategorieStatut Categorie(TicketSprintHistorique t, DateOnly jour) =>
        t.Changements.LastOrDefault(c => c.Jour <= jour)?.Categorie ?? t.CategorieInitiale;

    /// <summary>Minimum, maximum, moyenne (un chiffre après la virgule) et médiane des votes ; null sans vote.</summary>
    public static (decimal Min, decimal Max, decimal Moyenne, decimal Mediane)? StatistiquesVotes(IReadOnlyCollection<decimal> votes)
    {
        if (votes.Count == 0)
        {
            return null;
        }

        var tries = votes.Order().ToList();
        var milieu = tries.Count / 2;
        var mediane = tries.Count % 2 == 1 ? tries[milieu] : (tries[milieu - 1] + tries[milieu]) / 2;
        return (tries[0], tries[^1], Math.Round(tries.Average(), 1, MidpointRounding.AwayFromZero), mediane);
    }
}
