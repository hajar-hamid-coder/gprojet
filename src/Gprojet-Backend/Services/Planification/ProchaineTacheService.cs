using Gprojet.Backend.Entities.Planification;
using Gprojet.Backend.Repositories.Planification;

namespace Gprojet.Backend.Services.Planification;

public sealed class ProchaineTacheService(IDependanceTacheRepository dependances) : IProchaineTacheService
{
    public async Task<Tache?> ChoisirAsync(IReadOnlyList<Tache> candidates, CancellationToken ct = default)
    {
        if (candidates.Count == 0)
        {
            return null;
        }

        var entrantes = (await dependances.ListerPredecesseursDeAsync([.. candidates.Select(t => t.Id)], ct)).ToLookup(d => d.SuccesseurId);
        return candidates
            .Where(t => entrantes[t.Id].All(OrdonnancementService.EstSatisfaiteAuDemarrage))
            .OrderByDescending(t => t.Priorite)
            .ThenBy(t => t.DateDebutPrevue ?? DateOnly.MaxValue)
            .ThenBy(t => t.Projet.Code, StringComparer.Ordinal)
            .ThenBy(t => t.CodeWbs, StringComparer.Ordinal)
            .FirstOrDefault();
    }
}
