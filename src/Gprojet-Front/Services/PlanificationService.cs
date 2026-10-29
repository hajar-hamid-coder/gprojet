using Gprojet.Backend.Contracts.Planification;
using Gprojet.Front.Api;
using Gprojet.Front.Models.Planification;

namespace Gprojet.Front.Services;

/// <summary>Logique d'écran de la planification d'un projet et de « mon travail ». Les erreurs d'API (<see cref="ApiException"/>) remontent à la page.</summary>
public sealed class PlanificationService(PlanificationApiClient api, ChargementService chargement)
{
    public async Task<PlanProjet> ChargerAsync(Guid projetId, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        var phases = api.ListerPhasesAsync(projetId, ct);
        var taches = api.ListerTachesAsync(projetId, ct);
        var tickets = api.ListerTicketsAsync(projetId, ct);
        var workflows = api.ListerWorkflowsAsync(ct);
        var transitions = api.ListerTransitionsAutoriseesAsync(projetId, ct);
        return new PlanProjet(await phases, await taches, await tickets, await workflows, await transitions);
    }

    public async Task<TicketDto> TransiterAsync(Guid projetId, TicketDto ticket, Guid statutVersId, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.TransiterAsync(projetId, ticket.Id, new TransiterTicketDto(statutVersId, ticket.Version), ct) ?? ticket;
    }

    public async Task<Ordonnancement> ChargerOrdonnancementAsync(Guid projetId, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        var taches = api.ListerTachesAsync(projetId, ct);
        var planning = api.ListerPlanningAsync(projetId, ct);
        var dependances = api.ListerDependancesAsync(projetId, ct);
        return new Ordonnancement(await taches, await planning, await dependances);
    }

    /// <summary>
    /// Enregistre les nouvelles dates prévues (PUT de la tâche, version comprise : 409 si elle a changé) puis relit le planning que le
    /// serveur a recalculé dans la même transaction : le chemin critique reste l'autorité et peut recaler la tâche.
    /// </summary>
    public async Task<Ordonnancement> DeplacerTacheAsync(Guid projetId, TacheDto tache, DateOnly debut, DateOnly fin, CancellationToken ct = default)
    {
        using (chargement.Demarrer())
        {
            await api.ModifierTacheAsync(projetId, tache.Id, Saisie(tache, debut, fin), ct);
        }

        return await ChargerOrdonnancementAsync(projetId, ct);
    }

    /// <summary>
    /// Saisie complète reconstruite depuis la tâche lue : seules les dates changent. La charge probable n'étant pas relue, elle est
    /// déduite de E = (O + 4M + P) / 6, bornée à [O, P] (écart d'arrondi au centième d'heure au plus).
    /// </summary>
    public static SaisieTacheDto Saisie(TacheDto t, DateOnly debut, DateOnly fin)
    {
        decimal? probable = t is { ChargeOptimisteH: { } o, ChargePessimisteH: { } p, ChargeEstimeeH: { } e }
            ? Math.Clamp((6 * e - o - p) / 4, o, p)
            : null;
        return new SaisieTacheDto(
            t.Titre, null, t.Description, t.ModeExecution, t.Priorite, t.ResponsableId, debut, fin,
            probable is null ? null : t.ChargeOptimisteH, probable, probable is null ? null : t.ChargePessimisteH,
            t.ChargeEstimeeH, t.EstRecurrente, t.RegleRecurrence, null, t.Version);
    }

    public async Task<MonTravail> ChargerMonTravailAsync(CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        var prochaine = api.ObtenirProchaineTacheAsync(ct);
        var tickets = api.ListerMesTicketsAsync(ct);
        var workflows = api.ListerWorkflowsAsync(ct);
        return new MonTravail(await prochaine, await tickets, (await workflows).SelectMany(w => w.Statuts).ToDictionary(s => s.Id));
    }
}
