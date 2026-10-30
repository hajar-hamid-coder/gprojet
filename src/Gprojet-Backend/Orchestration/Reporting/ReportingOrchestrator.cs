using Gprojet.Backend.Common;
using Gprojet.Backend.Contracts.Reporting;
using Gprojet.Backend.Mapping.Reporting;
using Gprojet.Backend.Services.Reporting;

namespace Gprojet.Backend.Orchestration.Reporting;

/// <summary>Cas d'usage de lecture du reporting hiérarchique, limités au périmètre de l'appelant (403 hors rôle).</summary>
public sealed class ReportingOrchestrator(IReportingService service, IPerimetreCourant perimetre)
{
    public async Task<TableauDeBordDirecteurDto> TableauDeBordDirecteurAsync(Guid? entiteId = null, CancellationToken ct = default) =>
        TableauDeBordMapper.VersDto(await service.TableauDeBordDirecteurAsync(await perimetre.ObtenirAsync(ct), entiteId, ct));

    public async Task<TableauDeBordDirecteurDto> TableauDeBordDivisionAsync(Guid? entiteId = null, CancellationToken ct = default) =>
        TableauDeBordMapper.VersDto(await service.TableauDeBordDivisionAsync(await perimetre.ObtenirAsync(ct), entiteId, ct));

    public async Task<TableauDeBordServiceDto> TableauDeBordServiceAsync(CancellationToken ct = default) =>
        TableauDeBordMapper.VersDto(await service.TableauDeBordServiceAsync(await perimetre.ObtenirAsync(ct), ct));

    public async Task<TableauDeBordAgentDto> TableauDeBordAgentAsync(CancellationToken ct = default) =>
        TableauDeBordMapper.VersDto(await service.TableauDeBordAgentAsync(await perimetre.ObtenirAsync(ct), ct));
}
