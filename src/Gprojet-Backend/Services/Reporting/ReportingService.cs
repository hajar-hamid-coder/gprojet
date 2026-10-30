using Gprojet.Backend.Common;
using Gprojet.Backend.Common.Reporting;
using Gprojet.Backend.Repositories.Organisation;
using Gprojet.Backend.Repositories.Reporting;

namespace Gprojet.Backend.Services.Reporting;

/// <summary>Assemble les requêtes de lecture du reporting (H-131) ; le filtrage par périmètre est fait par le repository.</summary>
public sealed class ReportingService(IReportingRepository reporting, IEntiteOrganisationnelleRepository entites, ICalendrierRepository calendrier) : IReportingService
{
    public Task<TableauDeBordDirecteur> TableauDeBordDirecteurAsync(Perimetre perimetre, CancellationToken ct = default) =>
        AssemblerAsync(perimetre, RoleHierarchique.Directeur, "Le tableau de bord du Directeur est réservé au Directeur.", ct);

    public Task<TableauDeBordDirecteur> TableauDeBordDivisionAsync(Perimetre perimetre, CancellationToken ct = default) =>
        AssemblerAsync(perimetre, RoleHierarchique.ChefDivision, "Le tableau de bord de la division est réservé au Chef de division.", ct);

    public async Task<TableauDeBordService> TableauDeBordServiceAsync(Perimetre perimetre, CancellationToken ct = default)
    {
        if (perimetre.Role != RoleHierarchique.ChefService)
        {
            throw new AccesRefuseException("Le tableau de bord du service est réservé au Chef de service.");
        }

        // Requêtes en série : un DbContext n'est pas thread-safe.
        return new TableauDeBordService(
            perimetre.Date,
            await calendrier.ObtenirHeuresParJourAsync(ct),
            await reporting.ChargesEtEcartsAsync(perimetre, ct),
            await reporting.EquipesAConstituerAsync(perimetre, ct),
            await reporting.ChargeParAgentAsync(perimetre, ct),
            await reporting.FeuillesAValiderAsync(perimetre, ct),
            await reporting.TachesBloqueesOuCritiquesAsync(perimetre, ct),
            await reporting.TicketsEnRetardAsync(perimetre, ct));
    }

    public async Task<TableauDeBordAgent> TableauDeBordAgentAsync(Perimetre perimetre, CancellationToken ct = default)
    {
        if (perimetre.Role != RoleHierarchique.Agent)
        {
            throw new AccesRefuseException("Le tableau de bord de l'agent est réservé aux agents.");
        }

        return new TableauDeBordAgent(
            perimetre.Date,
            await calendrier.ObtenirHeuresParJourAsync(ct),
            await reporting.TempsDeLaSemaineAsync(perimetre, ct),
            await reporting.MesTachesAsync(perimetre, ct),
            await reporting.MesTicketsAsync(perimetre, ct));
    }

    // Un chef ne voit que l'entité qu'il dirige : le comparatif porte sur ses sous-entités directes (divisions ou services).
    private async Task<TableauDeBordDirecteur> AssemblerAsync(Perimetre perimetre, RoleHierarchique role, string refus, CancellationToken ct)
    {
        if (perimetre.Role != role)
        {
            throw new AccesRefuseException(refus);
        }

        var direction = await entites.ObtenirDirigeeAsync(perimetre.AgentId, ct) ?? throw new AccesRefuseException("Aucune entité dirigée.");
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
