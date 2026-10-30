using Gprojet.Backend.Common;
using Gprojet.Backend.Common.Reporting;
using Gprojet.Backend.Repositories.Organisation;
using Gprojet.Backend.Repositories.Reporting;

namespace Gprojet.Backend.Services.Reporting;

/// <summary>Assemble les requêtes de lecture du reporting (H-131) ; le filtrage par périmètre est fait par le repository.</summary>
public sealed class ReportingService(IReportingRepository reporting, IEntiteOrganisationnelleRepository entites, ICalendrierRepository calendrier) : IReportingService
{
    public Task<TableauDeBordDirecteur> TableauDeBordDirecteurAsync(Perimetre perimetre, Guid? entiteId = null, CancellationToken ct = default) =>
        AssemblerAsync(perimetre, RoleHierarchique.Directeur, "Le tableau de bord du Directeur est réservé au Directeur.", entiteId, ct);

    public Task<TableauDeBordDirecteur> TableauDeBordDivisionAsync(Perimetre perimetre, Guid? entiteId = null, CancellationToken ct = default) =>
        AssemblerAsync(perimetre, RoleHierarchique.ChefDivision, "Le tableau de bord de la division est réservé au Chef de division.", entiteId, ct);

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

    // Un chef ne voit que son entité et celles en dessous : le comparatif porte sur les sous-entités directes de l'entité affichée et tous les
    // indicateurs sont bornés à son sous-arbre (le périmètre est réduit, jamais élargi).
    private async Task<TableauDeBordDirecteur> AssemblerAsync(Perimetre perimetre, RoleHierarchique role, string refus, Guid? entiteId, CancellationToken ct)
    {
        if (perimetre.Role != role)
        {
            throw new AccesRefuseException(refus);
        }

        var cible = await entites.ObtenirDirigeeAsync(perimetre.AgentId, ct) ?? throw new AccesRefuseException("Aucune entité dirigée.");
        if (entiteId is { } id && id != cible.Id)
        {
            // Introuvable ou hors périmètre : même refus, pour ne pas révéler l'existence de l'entité.
            cible = await entites.GetByIdAsync(id, ct);
            if (cible is null || !perimetre.Contient(cible.Chemin))
            {
                throw new AccesRefuseException("Entité hors de votre périmètre.");
            }
        }

        var fil = (await entites.ListerAsync(perimetre, ct))
            .Where(e => cible.Chemin == e.Chemin || cible.Chemin.StartsWith(e.Chemin + '.', StringComparison.Ordinal))
            .Select(e => new ElementFil(e.Id, e.Libelle)).ToList();
        var borne = perimetre with { Chemins = [cible.Chemin] };
        // Requêtes en série : un DbContext n'est pas thread-safe.
        return new TableauDeBordDirecteur(
            perimetre.Date,
            await calendrier.ObtenirHeuresParJourAsync(ct),
            await reporting.SynthesePortefeuilleAsync(borne, ct),
            await reporting.ComparerSousEntitesAsync(borne, cible.Id, ct),
            await reporting.AffectationsEnAttenteAsync(borne, ct),
            await reporting.RetardsAsync(borne, ct),
            await reporting.ValidationsEnAttenteAsync(borne, ct),
            await reporting.JalonsAEcheanceAsync(borne, ct),
            await reporting.RisquesCritiquesAsync(borne, ct),
            fil);
    }
}
