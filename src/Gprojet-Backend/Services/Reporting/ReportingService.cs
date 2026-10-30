using Gprojet.Backend.Common;
using Gprojet.Backend.Common.Reporting;
using Gprojet.Backend.Repositories.Organisation;
using Gprojet.Backend.Repositories.Reporting;

namespace Gprojet.Backend.Services.Reporting;

/// <summary>Assemble les requêtes de lecture du reporting (H-131) ; le filtrage par périmètre est fait par le repository.</summary>
public sealed class ReportingService(IReportingRepository reporting, IEntiteOrganisationnelleRepository entites, ICalendrierRepository calendrier) : IReportingService
{
    public async Task<TableauDeBordDirecteur> TableauDeBordDirecteurAsync(Perimetre perimetre, CancellationToken ct = default)
    {
        if (perimetre.Role != RoleHierarchique.Directeur)
        {
            throw new AccesRefuseException("Le tableau de bord du Directeur est réservé au Directeur.");
        }

        var direction = await entites.ObtenirDirigeeAsync(perimetre.AgentId, ct) ?? throw new AccesRefuseException("Aucune direction dirigée.");
        // Requêtes en série : un DbContext n'est pas thread-safe.
        return new TableauDeBordDirecteur(
            perimetre.Date,
            await calendrier.ObtenirHeuresParJourAsync(ct),
            await reporting.SynthesePortefeuilleAsync(perimetre, ct),
            await reporting.ComparerSousEntitesAsync(perimetre, direction.Id, ct),
            await reporting.AffectationsEnAttenteAsync(perimetre, ct),
            await reporting.RetardsAsync(perimetre, ct),
            await reporting.ValidationsEnAttenteAsync(perimetre, ct),
            await reporting.JalonsAEcheanceAsync(perimetre, ct),
            await reporting.RisquesCritiquesAsync(perimetre, ct));
    }
}
