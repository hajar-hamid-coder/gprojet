using Gprojet.Backend.Entities.Planification;

namespace Gprojet.Backend.Services.Planification;

/// <summary>
/// Calcul pur de la comparaison baseline / planifié / réel (sans base). <c>ecartJours</c> donne le nombre de jours ouvrés
/// de <c>de</c> à <c>vers</c> (positif si <c>vers</c> est plus tard). Une tâche est rattachée à sa phase actuelle (la baseline ne fige pas la
/// phase). Phase : début = min, fin = max, charge = somme ; réel : début = min des débuts réels, fin réelle seulement si toutes ses
/// tâches actuelles sont terminées (max), reste = somme.
/// </summary>
internal static class ComparateurBaseline
{
    private const string PhaseSupprimee = "(phase supprimée)";

    /// <param name="lignes">Lignes de la baseline, avec leur <see cref="BaselineTache.Tache"/>.</param>
    /// <param name="courantes">Tâches actuelles du projet.</param>
    /// <param name="phases">Phases actuelles, par ordre.</param>
    /// <param name="ecartJours">Jours ouvrés de la première date à la seconde.</param>
    public static ComparaisonBaseline Comparer(IReadOnlyList<BaselineTache> lignes, IReadOnlyList<Tache> courantes, IReadOnlyList<Phase> phases, Func<DateOnly, DateOnly, int> ecartJours)
    {
        var actuelles = courantes.ToDictionary(t => t.Id);
        var figees = lignes.ToDictionary(l => l.TacheId);
        var supprimees = lignes.Where(l => !actuelles.ContainsKey(l.TacheId)).Select(l => l.Tache).OrderBy(t => t.CodeWbs, StringComparer.Ordinal);
        var toutes = courantes.Concat(supprimees).ToList();

        PhotoPlanning? Figee(Tache t) => figees.TryGetValue(t.Id, out var l) ? new PhotoPlanning(l.DateDebut, l.DateFin, l.ChargeH) : null;
        PhotoPlanning? Prevue(Tache t) => actuelles.ContainsKey(t.Id) ? new PhotoPlanning(t.DateDebutPrevue, t.DateFinPrevue, t.ChargeEstimeeH) : null;

        var taches = toutes.Select(t => Ligne(t.Id, t.PhaseId, t.CodeWbs, t.Titre, Figee(t), Prevue(t), actuelles.ContainsKey(t.Id) ? [t] : [], ecartJours)).ToList();

        var nomsPhases = phases.ToDictionary(p => p.Id, p => p.Nom);
        var ordrePhases = phases.Select(p => p.Id).Concat(toutes.Select(t => t.PhaseId).Where(id => !nomsPhases.ContainsKey(id)).Distinct()).ToList();
        var resumes = new List<LigneComparaison>();
        foreach (var phaseId in ordrePhases)
        {
            var membres = toutes.Where(t => t.PhaseId == phaseId).ToList();
            if (membres.Count == 0)
            {
                continue;
            }

            var actuels = membres.Where(t => actuelles.ContainsKey(t.Id)).ToList();
            resumes.Add(Ligne(phaseId, null, null, nomsPhases.GetValueOrDefault(phaseId, PhaseSupprimee),
                Agreger(membres.Select(Figee).OfType<PhotoPlanning>()), Agreger(actuels.Select(Prevue).OfType<PhotoPlanning>()), actuels, ecartJours));
        }

        return new ComparaisonBaseline(resumes, taches);
    }

    private static PhotoPlanning? Agreger(IEnumerable<PhotoPlanning> photos)
    {
        var liste = photos.ToList();
        return liste.Count == 0
            ? null
            : new PhotoPlanning(liste.Min(p => p.Debut), liste.Max(p => p.Fin), liste.Sum(p => p.ChargeH ?? 0m));
    }

    /// <summary><paramref name="actuels"/> : tâches actuelles couvertes par la ligne (une seule pour une tâche, aucune si elle a disparu).</summary>
    private static LigneComparaison Ligne(Guid id, Guid? phaseId, string? code, string libelle, PhotoPlanning? baseline, PhotoPlanning? prevu, List<Tache> actuels, Func<DateOnly, DateOnly, int> ecartJours)
    {
        var etat = baseline is null ? EtatComparaison.Ajoutee : prevu is null ? EtatComparaison.Supprimee : EtatComparaison.Presente;
        var debutReel = actuels.Where(t => t.DateDebutReelle is not null).Select(t => t.DateDebutReelle).Min();
        var finReelle = actuels.Count > 0 && actuels.All(t => t.DateFinReelle is not null) ? actuels.Max(t => t.DateFinReelle) : null;
        var reste = actuels.Count == 0 ? (decimal?)null : actuels.Sum(t => t.ResteAFaireH ?? 0m);

        int? Ecart(DateOnly? de, DateOnly? vers) => de is { } a && vers is { } b ? ecartJours(a, b) : null;

        return new LigneComparaison(id, phaseId, code, libelle, etat, baseline, prevu, debutReel, finReelle, reste,
            Ecart(baseline?.Debut, prevu?.Debut),
            Ecart(baseline?.Fin, prevu?.Fin),
            baseline is not null && prevu is not null ? (prevu.ChargeH ?? 0m) - (baseline.ChargeH ?? 0m) : null,
            Ecart(baseline?.Debut, debutReel),
            Ecart(baseline?.Fin, finReelle));
    }
}
