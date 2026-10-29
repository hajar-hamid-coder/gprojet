using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Organisation;
using Gprojet.Backend.Entities.Planification;
using Gprojet.Backend.Entities.Projets;
using Gprojet.Backend.Repositories.Organisation;
using Gprojet.Backend.Repositories.Planification;
using Gprojet.Backend.Services.Planification.Evenements;
using Gprojet.Backend.Services.Projets;

namespace Gprojet.Backend.Services.Planification;

public sealed class PlanningService(
    ITacheRepository taches,
    IDependanceTacheRepository dependances,
    ICalendrierRepository calendrier,
    IAbsenceRepository absences,
    ISuiviProjetService suivi) : IPlanningService
{
    private const int HorizonInitialJours = 366;

    public async Task<FinProjetGlissee?> RecalculerAsync(Projet projet, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureTachesAsync(projet, acteurId, jour, ct);
        if (Origine(projet) is null)
        {
            throw new RegleMetierException("Renseignez la date de début prévue du projet avant de calculer son planning.");
        }

        return await AppliquerAsync(projet, acteurId, ct);
    }

    public async Task<FinProjetGlissee?> AppliquerAsync(Projet projet, Guid acteurId, CancellationToken ct = default)
    {
        if (Origine(projet) is not { } origine)
        {
            return null;
        }

        var liste = await taches.ListerPourPlanningAsync(projet.Id, ct);
        var ids = liste.Select(t => t.Id).ToHashSet();
        var liens = (await dependances.ListerAsync(projet.Id, ct))
            .Where(d => ids.Contains(d.PredecesseurId) && ids.Contains(d.SuccesseurId))
            .Select(d => new LienCpm(d.PredecesseurId, d.SuccesseurId, d.TypeLien, (int)Math.Round(d.DelaiJ, MidpointRounding.AwayFromZero)))
            .ToList();
        var heuresParJour = await calendrier.ObtenirHeuresParJourAsync(ct);
        var semaine = await calendrier.ObtenirJoursSemaineOuvresAsync(ct);
        var agents = liste.Where(t => t.ResponsableId is not null).Select(t => t.ResponsableId!.Value).Distinct().ToList();
        var debut = liste.Where(t => t.DateDebutReelle is not null).Select(t => t.DateDebutReelle!.Value).Append(origine).Min();

        // Fériés et absences chargés en lot sur un horizon, élargi tant que la fin calculée le dépasse.
        for (var horizon = HorizonInitialJours; ; horizon *= 2)
        {
            var fin = origine.AddDays(horizon);
            var feries = (await calendrier.ListerAsync(debut, fin, ct)).Select(j => j.DateFerie).ToHashSet();
            var calendrierOuvre = new CalendrierOuvre(origine, semaine, feries);
            var parAgent = (await absences.ListerAsync(agents, debut, fin, ct)).ToLookup(a => a.AgentId);
            var activites = liste.Select(t => Activite(t, calendrierOuvre, heuresParJour, semaine.Count, parAgent, debut, fin)).ToList();
            var resultat = MoteurCpm.Calculer(activites, liens);
            if (calendrierOuvre.Jour(Math.Max(resultat.FinProjet - 1, 0)) <= fin)
            {
                return Ecrire(projet, liste, resultat, calendrierOuvre, acteurId);
            }
        }
    }

    private static DateOnly? Origine(Projet projet) => projet.DateDebutPrevue ?? projet.DateDebutReelle;

    private static ActiviteCpm Activite(Tache t, CalendrierOuvre calendrierOuvre, decimal heuresParJour, int joursSemaine, ILookup<Guid, Absence> absences, DateOnly debut, DateOnly fin)
    {
        // Agent sans capacité hebdomadaire : traité comme à plein temps, sinon la tâche ne finirait jamais.
        var capacite = t.Responsable is { CapaciteHebdoH: > 0 } r ? r.CapaciteHebdoH / (heuresParJour * joursSemaine) : 1m;
        var capacites = new Dictionary<int, decimal>();
        foreach (var a in t.ResponsableId is { } id ? absences[id] : [])
        {
            for (var j = a.DateDebut < debut ? debut : a.DateDebut; j <= a.DateFin && j <= fin; j = j.AddDays(1))
            {
                if (calendrierOuvre.EstOuvre(j))
                {
                    var index = calendrierOuvre.Index(j);
                    var reste = a.DemiJournee ? capacite / 2 : 0m;
                    capacites[index] = capacites.TryGetValue(index, out var deja) ? Math.Min(deja, reste) : reste;
                }
            }
        }

        var debutImpose = t.DateDebutReelle is { } d ? calendrierOuvre.Index(d) : (int?)null;
        var finImposee = debutImpose is not null && t.DateFinReelle is { } f ? calendrierOuvre.Index(f.AddDays(1)) : (int?)null;
        return new ActiviteCpm(t.Id, Math.Max(t.ChargeEstimeeH ?? 0m, 0m) / heuresParJour, capacite, capacites, debutImpose, finImposee);
    }

    private static FinProjetGlissee? Ecrire(Projet projet, List<Tache> liste, ResultatCpm resultat, CalendrierOuvre calendrierOuvre, Guid acteurId)
    {
        var ancienneFin = liste.Max(t => t.DateFinPrevue);
        foreach (var t in liste)
        {
            var r = resultat.Activites[t.Id];
            t.DateDebutPrevue = calendrierOuvre.Jour(r.DebutTot);
            t.DateFinPrevue = r.FinTot > r.DebutTot ? calendrierOuvre.Jour(r.FinTot - 1) : t.DateDebutPrevue;
            t.MargeTotaleJ = r.MargeTotale;
            t.MargeLibreJ = r.MargeLibre;
            t.EstCritique = r.EstCritique;
        }

        var nouvelleFin = liste.Max(t => t.DateFinPrevue);
        if (ancienneFin is not { } avant || nouvelleFin is not { } apres || apres <= avant)
        {
            return null;
        }

        var glissement = calendrierOuvre.Index(apres.AddDays(1)) - calendrierOuvre.Index(avant.AddDays(1));
        return new FinProjetGlissee(projet.Id, projet.ChefProjetId, avant, apres, glissement, acteurId);
    }
}
