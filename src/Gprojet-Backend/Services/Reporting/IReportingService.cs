using Gprojet.Backend.Common;
using Gprojet.Backend.Common.Reporting;

namespace Gprojet.Backend.Services.Reporting;

/// <summary>Indicateurs de reporting par rôle, toujours bornés au périmètre fourni.</summary>
public interface IReportingService
{
    /// <summary>Tableau de bord du Directeur ; <see cref="AccesRefuseException"/> pour tout autre rôle.</summary>
    /// <remarks><paramref name="entiteId"/> = entité examinée (drill-down), par défaut l'entité dirigée ; hors périmètre : <see cref="AccesRefuseException"/>, jamais d'élargissement.</remarks>
    Task<TableauDeBordDirecteur> TableauDeBordDirecteurAsync(Perimetre perimetre, Guid? entiteId = null, CancellationToken ct = default);

    /// <summary>Tableau de bord du chef de division (même forme ; « Divisions » = ses services) ; <see cref="AccesRefuseException"/> pour tout autre rôle.</summary>
    Task<TableauDeBordDirecteur> TableauDeBordDivisionAsync(Perimetre perimetre, Guid? entiteId = null, CancellationToken ct = default);

    /// <summary>Tableau de bord du chef de service ; <see cref="AccesRefuseException"/> pour tout autre rôle.</summary>
    Task<TableauDeBordService> TableauDeBordServiceAsync(Perimetre perimetre, CancellationToken ct = default);

    /// <summary>Tableau de bord de l'agent (ses seules données) ; <see cref="AccesRefuseException"/> pour un chef.</summary>
    Task<TableauDeBordAgent> TableauDeBordAgentAsync(Perimetre perimetre, CancellationToken ct = default);
}
