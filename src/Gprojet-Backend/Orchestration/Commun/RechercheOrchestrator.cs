using Gprojet.Backend.Common;
using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Mapping.Commun;
using Gprojet.Backend.Services.Commun;

namespace Gprojet.Backend.Orchestration.Commun;

/// <summary>Recherche globale : le périmètre de l'appelant borne chaque requête.</summary>
public sealed class RechercheOrchestrator(IRechercheService service, IPerimetreCourant perimetre)
{
    public async Task<IReadOnlyList<ResultatRechercheDto>> RechercherAsync(string? requete, int limite, CancellationToken ct = default) =>
        [.. (await service.RechercherAsync(await perimetre.ObtenirAsync(ct), requete, limite, ct)).Select(RechercheMapper.VersDto)];
}
