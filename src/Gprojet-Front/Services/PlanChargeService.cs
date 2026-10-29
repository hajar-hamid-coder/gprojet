using Gprojet.Backend.Contracts.Organisation;
using Gprojet.Backend.Contracts.Temps;
using Gprojet.Front.Api;
using Gprojet.Front.Models.Temps;

namespace Gprojet.Front.Services;

/// <summary>Carte de chaleur du plan de charge : un appel niveau agent par semaine (H-126). Les erreurs d'API remontent à la page.</summary>
public sealed class PlanChargeService(TempsApiClient api, OrganisationApiClient organisation, ChargementService chargement)
{
    public const int Parallelisme = 4;

    public async Task<CarteCharge> ChargerAsync(DateOnly premierLundi, int semaines, Guid? entiteId, Guid? competenceId, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        var lundis = Enumerable.Range(0, semaines).Select(i => premierLundi.AddDays(7 * i)).ToList();
        using var limite = new SemaphoreSlim(Parallelisme);
        var appels = lundis.Select(async lundi =>
        {
            await limite.WaitAsync(ct);
            try
            {
                return (Lundi: lundi, Lignes: await api.ObtenirPlanChargeAsync(lundi, lundi.AddDays(6), NiveauDePlanCharge.Agent, entiteId, ct), Erreur: (Exception?)null);
            }
            catch (Exception e) when (e is ApiException or HttpRequestException)
            {
                return (Lundi: lundi, Lignes: (IReadOnlyList<LignePlanChargeDto>?)null, Erreur: e);
            }
            finally
            {
                limite.Release();
            }
        }).ToList();
        var agentsFiltres = competenceId is { } c ? AgentsAvecCompetenceAsync(entiteId, c, ct) : null;
        var resultats = await Task.WhenAll(appels);

        // Toutes les semaines en échec : l'erreur (403, 404...) est celle de la demande, pas un incident isolé.
        if (resultats.All(r => r.Erreur is not null))
        {
            throw resultats[0].Erreur!;
        }

        var ids = agentsFiltres is null ? null : await agentsFiltres;
        var agents = resultats.Where(r => r.Lignes is not null).SelectMany(r => r.Lignes!.Select(l => (r.Lundi, Ligne: l)))
            .Where(x => ids is null || ids.Contains(x.Ligne.Id))
            .GroupBy(x => x.Ligne.Id)
            .Select(g => new LigneCarteCharge(g.Key, g.First().Ligne.Libelle, g.ToDictionary(x => x.Lundi, x => x.Ligne)))
            .OrderBy(a => a.Libelle, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
        return new CarteCharge(lundis, agents, [.. resultats.Where(r => r.Erreur is not null).Select(r => r.Lundi)]);
    }

    private async Task<HashSet<Guid>> AgentsAvecCompetenceAsync(Guid? entiteId, Guid competenceId, CancellationToken ct)
    {
        var ids = new HashSet<Guid>();
        for (var page = 1; ; page++)
        {
            var p = await organisation.RechercherAgentsAsync(new AgentRechercheDto { EntiteId = entiteId, CompetenceId = competenceId, Page = page, Taille = OrganisationService.TailleMax }, ct);
            ids.UnionWith(p.Elements.Select(a => a.Id));
            if (page >= p.NombrePages)
            {
                return ids;
            }
        }
    }
}
