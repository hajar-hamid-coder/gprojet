using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Organisation;
using Gprojet.Backend.Repositories.Organisation;
using Gprojet.Backend.Repositories.Temps;
using Gprojet.Backend.Services.Planification;

namespace Gprojet.Backend.Services.Temps;

/// <summary>
/// Plan de charge (H-122). Capacité d'un agent sur [début, fin] = (jours ouvrés de l'organisation, fériés exclus, − jours d'absence ouvrés
/// couverts, 0,5 par jour de demi-journée) × capacité hebdomadaire / nombre de jours ouvrés par semaine (donc × heures par jour quand la
/// semaine fait 40 h sur 5 jours) ; capacité hebdomadaire 0 = non renseignée, d'où <c>temps.capacite_hebdo_defaut_h</c>.
/// Charge projet = reste à faire des tâches non terminées dont l'agent est responsable, réparti à parts égales sur les jours ouvrés de leurs
/// dates prévues ; seule la part qui tombe dans la période compte. Tâche sans date de début ou de fin (ou sans jour ouvré) : exclue et comptée
/// dans <see cref="LignePlanCharge.TachesSansDates"/>. Hors projet = saisies des catégories hors projet des feuilles SOUMISE, VALIDEE et
/// VERROUILLEE (le déclaré compte même avant validation, un rejet ou un brouillon non). Entité = somme des capacités et des charges de ses
/// agents (rattachement actuel) puis un seul rapport : jamais une moyenne de taux. Le quota d'affectation (<c>quota_pct</c>) borne la part
/// d'un agent sur un projet et n'entre pas dans l'occupation globale : la charge est déjà en heures absolues.
/// </summary>
public sealed class PlanChargeService(IPlanChargeRepository plan, ICalendrierRepository calendrier) : IPlanChargeService
{
    public async Task<IReadOnlyList<LignePlanCharge>> CalculerAsync(Perimetre perimetre, DateOnly debut, DateOnly fin, NiveauPlanCharge niveau, Guid? entiteId, CancellationToken ct = default)
    {
        if (perimetre.Chemins.Count == 0)
        {
            throw new AccesRefuseException("Le plan de charge est réservé aux chefs d'entité et à leurs délégataires.");
        }

        var visibles = (await plan.ListerEntitesAsync(ct)).Where(e => perimetre.Contient(e.Chemin)).ToList();
        var portee = visibles;
        if (entiteId is { } id)
        {
            var racine = visibles.FirstOrDefault(e => e.Id == id) ?? throw new IntrouvableException("Entité introuvable.");
            portee = [.. visibles.Where(e => Sous(e.Chemin, racine.Chemin))];
        }

        var donnees = await plan.ChargerAsync([.. portee.Select(e => e.Id)], debut, fin, ct);
        var heuresParJour = await calendrier.ObtenirHeuresParJourAsync(ct);
        var semaine = await calendrier.ObtenirJoursSemaineOuvresAsync(ct);
        var dates = donnees.Taches.SelectMany(t => new[] { t.Debut, t.Fin }).Where(d => d is not null).Select(d => d!.Value).Append(debut).Append(fin).ToList();
        var feries = (await calendrier.ListerAsync(dates.Min(), dates.Max(), ct)).Select(j => j.DateFerie).ToHashSet();
        var cal = new CalendrierOuvre(debut, semaine, feries);

        var parAgent = donnees.Agents.Select(a => Mesurer(a, donnees, cal, semaine.Count, debut, fin)).ToList();
        var chemins = portee.ToDictionary(e => e.Id, e => e.Chemin);

        IEnumerable<(Guid Id, string Libelle, Mesure Total)> lignes = niveau == NiveauPlanCharge.Agent
            ? parAgent.Select(m => (m.Agent!.Id, m.Agent.Nom, m))
            : portee.Where(e => e.Niveau == Niveau(niveau)).Select(e => (e.Id, e.Libelle, Mesure.Somme(parAgent.Where(m => Sous(chemins[m.Agent!.EntiteId], e.Chemin)))));

        return [.. lignes.OrderBy(l => l.Libelle, StringComparer.CurrentCultureIgnoreCase).ThenBy(l => l.Id)
            .Select(l => Ligne(l.Id, l.Libelle, niveau, l.Total, heuresParJour, donnees))];
    }

    private static bool Sous(string chemin, string racine) => chemin == racine || chemin.StartsWith(racine + '.', StringComparison.Ordinal);

    private static NiveauEntite Niveau(NiveauPlanCharge n) => n switch
    {
        NiveauPlanCharge.Service => NiveauEntite.Service,
        NiveauPlanCharge.Division => NiveauEntite.Division,
        _ => NiveauEntite.Direction,
    };

    private static Mesure Mesurer(AgentPlanCharge agent, DonneesPlanCharge d, CalendrierOuvre cal, int joursParSemaine, DateOnly debut, DateOnly fin)
    {
        var absent = new Dictionary<DateOnly, decimal>();
        foreach (var a in d.Absences.Where(a => a.AgentId == agent.Id))
        {
            for (var jour = a.Debut < debut ? debut : a.Debut; jour <= (a.Fin > fin ? fin : a.Fin); jour = jour.AddDays(1))
            {
                if (cal.EstOuvre(jour))
                {
                    absent[jour] = Math.Max(absent.GetValueOrDefault(jour), a.DemiJournee ? 0.5m : 1m);
                }
            }
        }

        var hebdo = agent.CapaciteHebdoH > 0m ? agent.CapaciteHebdoH : d.CapaciteHebdoDefautH;
        var capacite = (OuvresDans(cal, debut, fin) - absent.Values.Sum()) * hebdo / joursParSemaine;

        var charge = 0m;
        var sansDates = 0;
        foreach (var t in d.Taches.Where(t => t.ResponsableId == agent.Id))
        {
            var total = t.Debut is { } td && t.Fin is { } tf && tf >= td ? OuvresDans(cal, td, tf) : 0;
            if (total == 0)
            {
                sansDates++;
                continue;
            }

            var (lo, hi) = (t.Debut!.Value > debut ? t.Debut.Value : debut, t.Fin!.Value < fin ? t.Fin.Value : fin);
            charge += lo <= hi ? t.ResteH * OuvresDans(cal, lo, hi) / total : 0m;
        }

        return new Mesure(agent, Math.Max(capacite, 0m), charge, d.HorsProjetH.GetValueOrDefault(agent.Id), sansDates);
    }

    private static int OuvresDans(CalendrierOuvre cal, DateOnly de, DateOnly a) => cal.Index(a.AddDays(1)) - cal.Index(de);

    private static LignePlanCharge Ligne(Guid id, string libelle, NiveauPlanCharge niveau, Mesure m, decimal heuresParJour, DonneesPlanCharge d)
    {
        var occupeH = m.ChargeH + m.HorsProjetH;
        var statut = m.CapaciteH == 0m
            ? (occupeH > 0m ? StatutOccupation.Surcharge : StatutOccupation.Ok)
            : occupeH * 100m > d.SeuilSurchargePct * m.CapaciteH ? StatutOccupation.Surcharge
            : occupeH * 100m < d.SeuilSousChargePct * m.CapaciteH ? StatutOccupation.SousCharge
            : StatutOccupation.Ok;
        return new LignePlanCharge(
            id,
            libelle,
            niveau,
            CalculCharge.Jours(m.CapaciteH, heuresParJour),
            CalculCharge.Jours(m.ChargeH, heuresParJour),
            CalculCharge.Jours(m.HorsProjetH, heuresParJour),
            m.CapaciteH == 0m ? null : Math.Round(occupeH / m.CapaciteH * 100m, 2, MidpointRounding.AwayFromZero),
            statut,
            m.SansDates);
    }

    /// <summary>Capacité, charge projet et hors projet (heures) d'un agent (<see cref="Agent"/> renseigné) ou d'un cumul d'agents.</summary>
    private sealed record Mesure(AgentPlanCharge? Agent, decimal CapaciteH, decimal ChargeH, decimal HorsProjetH, int SansDates)
    {
        public static Mesure Somme(IEnumerable<Mesure> mesures) => mesures.Aggregate(
            new Mesure(null, 0m, 0m, 0m, 0),
            (s, m) => new Mesure(null, s.CapaciteH + m.CapaciteH, s.ChargeH + m.ChargeH, s.HorsProjetH + m.HorsProjetH, s.SansDates + m.SansDates));
    }
}
