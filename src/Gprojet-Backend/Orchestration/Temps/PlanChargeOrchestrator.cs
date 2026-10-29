using FluentValidation;
using Gprojet.Backend.Common;
using Gprojet.Backend.Contracts.Temps;
using Gprojet.Backend.Mapping.Temps;
using Gprojet.Backend.Services.Temps;

namespace Gprojet.Backend.Orchestration.Temps;

/// <summary>Plan de charge et taux d'occupation (H-122), limités au périmètre de l'appelant : entité hors périmètre = 404, périmètre vide = 403.</summary>
public sealed class PlanChargeOrchestrator(IPlanChargeService service, IPerimetreCourant perimetre, IValidator<DemandePlanChargeDto> validateur)
{
    public async Task<IReadOnlyList<LignePlanChargeDto>> LireAsync(DemandePlanChargeDto demande, CancellationToken ct = default)
    {
        await validateur.ValidateAndThrowAsync(demande, ct);
        var lignes = await service.CalculerAsync(await perimetre.ObtenirAsync(ct), demande.Debut, demande.Fin, PlanChargeMapper.VersService(demande.Niveau), demande.EntiteId, ct);
        return [.. lignes.Select(PlanChargeMapper.VersDto)];
    }
}
