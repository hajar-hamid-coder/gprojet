using Gprojet.Backend.Common;
using Gprojet.Backend.Contracts.Temps;
using Gprojet.Backend.Mapping.Temps;
using Gprojet.Backend.Repositories.Projets;
using Gprojet.Backend.Services.Temps;

namespace Gprojet.Backend.Orchestration.Temps;

/// <summary>Synthèse prévu / consommé / reste à faire d'un projet (H-120). Projet hors périmètre de lecture : 404.</summary>
public sealed class SyntheseTempsOrchestrator(IProjetRepository projets, ISyntheseChargeService service, IPerimetreCourant perimetre, IHorloge horloge)
{
    public async Task<SyntheseTempsDto> LireAsync(Guid projetId, CancellationToken ct = default)
    {
        if (!await projets.EstVisibleAsync(projetId, await perimetre.ObtenirAsync(ct), ct))
        {
            throw new IntrouvableException("Projet introuvable.");
        }

        var synthese = await service.CalculerAsync(projetId, horloge.Aujourdhui, ct) ?? throw new IntrouvableException("Projet introuvable.");
        return SyntheseTempsMapper.VersDto(synthese);
    }
}
