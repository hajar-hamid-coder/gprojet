using Gprojet.Backend.Common;
using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Mapping.Commun;
using Gprojet.Backend.Services.Commun;

namespace Gprojet.Backend.Orchestration.Commun;

/// <summary>Lecture seule : frise d'un élément (périmètre) et vérification d'intégrité du journal (administration).</summary>
public sealed class HistoriqueOrchestrator(IHistoriqueService service, IPerimetreCourant perimetre)
{
    public async Task<IReadOnlyList<HistoriqueDto>> FriseAsync(TypeDeCibleCommentaire type, Guid cibleId, CancellationToken ct = default) =>
        [.. (await service.FriseAsync(CommentaireMapper.VersEntite(type), cibleId, await perimetre.ObtenirAsync(ct), ct)).Select(HistoriqueMapper.VersDto)];

    public async Task<VerificationChaineDto> VerifierChaineAsync(CancellationToken ct = default) =>
        HistoriqueMapper.VersDto(await service.VerifierChaineAsync(ct));
}
