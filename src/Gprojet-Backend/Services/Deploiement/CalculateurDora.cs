using Gprojet.Backend.Entities.Deploiement;

namespace Gprojet.Backend.Services.Deploiement;

/// <summary>
/// Indicateurs DORA, fonction pure sur l'historique d'UN environnement. Définitions retenues :
/// <list type="bullet">
/// <item>Instant d'une exécution = FinLe, à défaut DebutLe. Seules les exécutions REUSSI / ECHEC comptent (PLANIFIE, EN_COURS et ANNULE sont ignorées).</item>
/// <item>Déploiement = exécution non rollback. Fenêtre = (maintenant - jours, maintenant].</item>
/// <item>Fréquence = déploiements REUSSI de la fenêtre par semaine (jours / 7) ; les rollbacks ne sont pas comptés.</item>
/// <item>Délai de livraison = durée DebutLe → FinLe d'un déploiement REUSSI (l'historique ne porte pas les dates de fusion des tickets) : médiane et moyenne.</item>
/// <item>Échec = déploiement ECHEC, ou REUSSI immédiatement suivi d'un rollback sur l'environnement. Taux = échecs / (REUSSI + ECHEC non rollback).</item>
/// <item>Rétablissement = durée entre le premier échec d'une série et le REUSSI suivant (le rollback réussi le plus souvent) ; médiane. Un échec non rétabli est ignoré.</item>
/// </list>
/// Classement : le plus faible des niveaux atteints sur les indicateurs calculables (seuils DORA simplifiés, voir <see cref="Classer"/>).
/// </summary>
public static class CalculateurDora
{
    public static IndicateursDora Calculer(IEnumerable<ExecutionDeploiement> historique, DateTimeOffset maintenant, int jours)
    {
        var debut = maintenant.AddDays(-jours);
        var sequence = historique
            .Where(e => e.Statut is StatutDeploiement.Reussi or StatutDeploiement.Echec)
            .Select(e => (E: e, T: e.FinLe ?? e.DebutLe))
            .Where(x => x.T is not null && x.T <= maintenant)
            .OrderBy(x => x.T).ThenBy(x => x.E.Id)
            .ToList();

        var reussis = new List<ExecutionDeploiement>();
        var termines = 0;
        var echecs = 0;
        var retablissements = new List<double>();
        DateTimeOffset? ouvert = null;
        for (var i = 0; i < sequence.Count; i++)
        {
            var (e, t) = sequence[i];
            if (e.Statut == StatutDeploiement.Reussi && ouvert is not null)
            {
                retablissements.Add((t!.Value - ouvert.Value).TotalHours);
                ouvert = null;
            }

            if (e.EstRollback)
            {
                continue;
            }

            var dansFenetre = t > debut;
            var echec = e.Statut == StatutDeploiement.Echec || (i + 1 < sequence.Count && sequence[i + 1].E.EstRollback);
            if (!dansFenetre)
            {
                continue;
            }

            termines++;
            if (e.Statut == StatutDeploiement.Reussi)
            {
                reussis.Add(e);
            }

            if (echec)
            {
                echecs++;
                ouvert ??= t;
            }
        }

        var delais = reussis.Where(e => e.DebutLe is not null && e.FinLe is not null).Select(e => (e.FinLe!.Value - e.DebutLe!.Value).TotalHours).ToList();
        double? parSemaine = reussis.Count == 0 ? null : reussis.Count / (jours / 7.0);
        double? taux = termines == 0 ? null : (double)echecs / termines;
        var moyenne = delais.Count == 0 ? (double?)null : delais.Average();
        var mediane = Mediane(delais);
        var mttr = Mediane(retablissements);
        return new IndicateursDora(jours, reussis.Count, parSemaine, mediane, moyenne, termines, echecs, taux, retablissements.Count, mttr, Classer(parSemaine, mediane, taux, mttr));
    }

    private static double? Mediane(List<double> valeurs)
    {
        if (valeurs.Count == 0)
        {
            return null;
        }

        valeurs.Sort();
        var m = valeurs.Count / 2;
        return valeurs.Count % 2 == 1 ? valeurs[m] : (valeurs[m - 1] + valeurs[m]) / 2;
    }

    // Niveau 3 = Élite ... 0 = Faible. Fréquence/semaine : >=7 élite, >=1 élevé, >=0,25 moyen. Délai (h) : <=24, <=168, <=720.
    // Taux d'échec : <=5 %, <=10 %, <=15 %. Rétablissement (h) : <=1, <=24, <=168.
    private static string? Classer(double? frequence, double? delai, double? taux, double? mttr)
    {
        var niveaux = new List<int>();
        if (frequence is { } f) { niveaux.Add(f >= 7 ? 3 : f >= 1 ? 2 : f >= 0.25 ? 1 : 0); }
        if (delai is { } d) { niveaux.Add(d <= 24 ? 3 : d <= 168 ? 2 : d <= 720 ? 1 : 0); }
        if (taux is { } t) { niveaux.Add(t <= 0.05 ? 3 : t <= 0.10 ? 2 : t <= 0.15 ? 1 : 0); }
        if (mttr is { } r) { niveaux.Add(r <= 1 ? 3 : r <= 24 ? 2 : r <= 168 ? 1 : 0); }
        return niveaux.Count == 0 ? null : new[] { "Faible", "Moyen", "Eleve", "Elite" }[niveaux.Min()];
    }
}
