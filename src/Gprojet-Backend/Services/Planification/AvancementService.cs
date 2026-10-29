using Gprojet.Backend.Entities.Projets;
using Gprojet.Backend.Repositories.Organisation;
using Gprojet.Backend.Repositories.Planification;
using Gprojet.Backend.Repositories.Projets;

namespace Gprojet.Backend.Services.Planification;

public sealed class AvancementService(ITacheRepository taches, ITicketRepository tickets, IPhaseRepository phases, IProjetRepository projets, ICalendrierRepository calendrier) : IAvancementService
{
    public async Task RecalculerAsync(Projet projet, CancellationToken ct = default)
    {
        var liste = await taches.ListerSuiviesDuProjetAsync(projet.Id, ct);
        var terminees = await taches.ListerIdsTermineesAsync(projet.Id, ct);
        var parTache = (await tickets.ListerPourAvancementAsync(projet.Id, ct)).ToLookup(t => t.TacheId);
        var cumuls = new Dictionary<Guid, CumulAvancement>();
        foreach (var t in liste)
        {
            var c = CalculAvancement.Tache(t.ChargeEstimeeH ?? 0m, terminees.Contains(t.Id), [.. parTache[t.Id]]);
            cumuls[t.Id] = c;
            t.ResteAFaireH = c.ResteH;
            t.AvancementPct = c.Pct;
        }

        var parPhase = liste.ToLookup(t => t.PhaseId);
        var cumulsPhases = new List<CumulAvancement>();
        foreach (var phase in await phases.ListerSuiviesAsync(projet.Id, ct))
        {
            var c = CalculAvancement.Agreger(parPhase[phase.Id].Select(t => cumuls[t.Id]));
            phase.ChargeEstimeeH = c.ChargeH;
            phase.AvancementPct = c.Pct;
            cumulsPhases.Add(c);
        }

        var total = CalculAvancement.Agreger(cumulsPhases);
        // Les caches de tâches et phases sont enregistrés par l'appelant ; ceux du projet partent tout de suite (UPDATE direct, xmin du projet périmé).
        await projets.EcrireAvancementAsync(projet.Id, Math.Round(total.ChargeH / await calendrier.ObtenirHeuresParJourAsync(ct), 2, MidpointRounding.AwayFromZero), total.Pct, ct);
    }
}
