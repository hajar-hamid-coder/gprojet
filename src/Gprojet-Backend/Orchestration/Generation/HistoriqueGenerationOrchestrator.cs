using Gprojet.Backend.Common;
using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Contracts.Generation;
using Gprojet.Backend.Mapping.Generation;
using Gprojet.Backend.Repositories.Generation;
using Gprojet.Backend.Repositories.Projets;

namespace Gprojet.Backend.Orchestration.Generation;

/// <summary>Historique des générations d'un projet (ou d'un de ses modèles), paginé, du plus récent au plus ancien ; projet hors périmètre : 404.</summary>
public sealed class HistoriqueGenerationOrchestrator(IProjetRepository projets, IPerimetreCourant perimetre, IGenerationRepository depot)
{
    public async Task<PageDto<ExecutionGenerationDto>> ListerAsync(Guid projetId, Guid? modeleId, PageRequete page, CancellationToken ct = default)
    {
        if (!await projets.EstVisibleAsync(projetId, await perimetre.ObtenirAsync(ct), ct))
        {
            throw new IntrouvableException("Projet introuvable.");
        }

        var resultat = await depot.ListerExecutionsAsync(projetId, modeleId, page, ct);
        return new PageDto<ExecutionGenerationDto>([.. resultat.Elements.Select(GenerationMapper.VersDto)], resultat.Total, resultat.Page, resultat.Taille);
    }
}
