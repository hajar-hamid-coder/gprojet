using Gprojet.Backend.Common;
using Gprojet.Backend.Common.Reporting;
using Gprojet.Backend.Contracts.Reporting;
using Gprojet.Backend.Mapping.Reporting;
using Gprojet.Backend.Services.Reporting;

namespace Gprojet.Backend.Orchestration.Reporting;

/// <summary>Cas d'usage de lecture du reporting hiérarchique, limités au périmètre de l'appelant (403 hors rôle).</summary>
public sealed class ReportingOrchestrator(IReportingService service, IPerimetreCourant perimetre, IExportRapportService export)
{
    public async Task<TableauDeBordDirecteurDto> TableauDeBordDirecteurAsync(Guid? entiteId = null, CancellationToken ct = default) =>
        TableauDeBordMapper.VersDto(await service.TableauDeBordDirecteurAsync(await perimetre.ObtenirAsync(ct), entiteId, ct));

    public async Task<TableauDeBordDirecteurDto> TableauDeBordDivisionAsync(Guid? entiteId = null, CancellationToken ct = default) =>
        TableauDeBordMapper.VersDto(await service.TableauDeBordDivisionAsync(await perimetre.ObtenirAsync(ct), entiteId, ct));

    public async Task<TableauDeBordServiceDto> TableauDeBordServiceAsync(CancellationToken ct = default) =>
        TableauDeBordMapper.VersDto(await service.TableauDeBordServiceAsync(await perimetre.ObtenirAsync(ct), ct));

    public async Task<TableauDeBordAgentDto> TableauDeBordAgentAsync(CancellationToken ct = default) =>
        TableauDeBordMapper.VersDto(await service.TableauDeBordAgentAsync(await perimetre.ObtenirAsync(ct), ct));

    /// <summary>Export Excel ou PDF d'un tableau de bord (directeur, division, service, agent) : mêmes données et même contrôle de périmètre que l'écran.</summary>
    /// <exception cref="RequeteInvalideException">Rapport inconnu.</exception>
    public async Task<FichierExport> ExporterAsync(string rapport, bool pdf, Guid? entiteId = null, CancellationToken ct = default)
    {
        var p = await perimetre.ObtenirAsync(ct);
        var donnees = rapport switch
        {
            "directeur" => RapportExportMapper.VersRapport(TableauDeBordMapper.VersDto(await service.TableauDeBordDirecteurAsync(p, entiteId, ct)), "Tableau de bord du Directeur", "Division"),
            "division" => RapportExportMapper.VersRapport(TableauDeBordMapper.VersDto(await service.TableauDeBordDivisionAsync(p, entiteId, ct)), "Tableau de bord de la division", "Service"),
            "service" => RapportExportMapper.VersRapport(TableauDeBordMapper.VersDto(await service.TableauDeBordServiceAsync(p, ct)), "Tableau de bord du service"),
            "agent" => RapportExportMapper.VersRapport(TableauDeBordMapper.VersDto(await service.TableauDeBordAgentAsync(p, ct)), "Tableau de bord de l'agent"),
            _ => throw new RequeteInvalideException($"Rapport inconnu : {rapport}."),
        };
        return pdf ? export.Pdf(donnees) : export.Excel(donnees);
    }
}
