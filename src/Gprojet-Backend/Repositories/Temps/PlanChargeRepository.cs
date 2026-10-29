using System.Globalization;
using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Commun;
using Gprojet.Backend.Entities.Organisation;
using Gprojet.Backend.Entities.Planification;
using Gprojet.Backend.Entities.Temps;
using Microsoft.EntityFrameworkCore;

namespace Gprojet.Backend.Repositories.Temps;

internal sealed class PlanChargeRepository(GpDbContext db) : IPlanChargeRepository
{
    public async Task<IReadOnlyList<EntitePlanCharge>> ListerEntitesAsync(CancellationToken ct = default) =>
        await db.Set<EntiteOrganisationnelle>().AsNoTracking().OrderBy(e => e.Chemin)
            .Select(e => new EntitePlanCharge(e.Id, e.Libelle, e.Niveau, e.Chemin)).ToListAsync(ct);

    public async Task<DonneesPlanCharge> ChargerAsync(IReadOnlyCollection<Guid> entiteIds, DateOnly debut, DateOnly fin, CancellationToken ct = default)
    {
        var agents = await db.Set<Agent>().AsNoTracking().Where(a => a.Actif && entiteIds.Contains(a.EntiteId)).OrderBy(a => a.Nom).ThenBy(a => a.Prenom).ThenBy(a => a.Id)
            .Select(a => new AgentPlanCharge(a.Id, a.Nom + " " + a.Prenom, a.EntiteId, a.CapaciteHebdoH)).ToListAsync(ct);
        var ids = agents.Select(a => a.Id).ToList();

        var absences = await db.Set<Absence>().AsNoTracking().Where(a => ids.Contains(a.AgentId) && a.DateDebut <= fin && a.DateFin >= debut)
            .Select(a => new AbsencePlanCharge(a.AgentId, a.DateDebut, a.DateFin, a.DemiJournee)).ToListAsync(ct);

        // Reste à faire : valeur saisie, sinon estimé × (1 − avancement) (même règle que la synthèse de charge).
        var taches = await db.Set<Tache>().AsNoTracking()
            .Where(t => t.ResponsableId != null && ids.Contains(t.ResponsableId.Value) && t.Statut.Categorie != CategorieStatut.Termine
                        && (t.DateDebutPrevue == null || t.DateFinPrevue == null || (t.DateDebutPrevue <= fin && t.DateFinPrevue >= debut)))
            .Select(t => new TachePlanCharge(t.ResponsableId!.Value, t.DateDebutPrevue, t.DateFinPrevue,
                t.ResteAFaireH ?? (t.ChargeEstimeeH ?? 0m) * (100m - t.AvancementPct) / 100m))
            .ToListAsync(ct);

        var horsProjet = await db.Set<SaisieTemps>().AsNoTracking()
            .Where(s => ids.Contains(s.AgentId) && s.DateSaisie >= debut && s.DateSaisie <= fin && !s.Categorie.EstProjet
                        && (s.Feuille.Statut == StatutFeuilleTemps.Soumise || s.Feuille.Statut == StatutFeuilleTemps.Validee || s.Feuille.Statut == StatutFeuilleTemps.Verrouillee))
            .GroupBy(s => s.AgentId).Select(g => new { AgentId = g.Key, Heures = g.Sum(s => s.DureeH) }).ToListAsync(ct);

        return new DonneesPlanCharge(
            agents,
            absences,
            [.. taches.Where(t => t.ResteH > 0m)],
            horsProjet.ToDictionary(x => x.AgentId, x => x.Heures),
            await ParametreAsync("temps.capacite_hebdo_defaut_h", 40m, ct),
            await ParametreAsync("temps.seuil_sous_charge_pct", 50m, ct),
            await ParametreAsync("temps.seuil_surcharge_pct", 100m, ct));
    }

    private async Task<decimal> ParametreAsync(string cle, decimal defaut, CancellationToken ct)
    {
        var valeur = await db.Set<Parametre>().AsNoTracking().Where(p => p.Cle == cle).Select(p => p.Valeur).FirstOrDefaultAsync(ct);
        return decimal.TryParse(valeur, NumberStyles.Number, CultureInfo.InvariantCulture, out var v) && v > 0 ? v : defaut;
    }
}
