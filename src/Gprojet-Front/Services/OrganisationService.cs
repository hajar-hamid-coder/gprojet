using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Contracts.Organisation;
using Gprojet.Front.Api;
using Gprojet.Front.Models.Organisation;

namespace Gprojet.Front.Services;

/// <summary>Logique d'écran de l'organigramme : arbre, membres, actions. Les erreurs d'API (<see cref="ApiException"/>) remontent à la page.</summary>
public sealed class OrganisationService(OrganisationApiClient api, ChargementService chargement)
{
    public const int TailleMembres = 10;

    /// <summary>Taille maximale acceptée par l'API ; sert aux listes de choix (nomination).</summary>
    public const int TailleMax = 200;

    public async Task<IReadOnlyList<EntiteOrganisationnelleDto>> ListerAsync(CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.ListerEntitesAsync(ct);
    }

    public async Task<PageDto<AgentDto>> ListerAgentsAsync(Guid entiteId, int page, int taille, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.RechercherAgentsAsync(entiteId, page, taille, ct);
    }

    public async Task<PageDto<AgentDto>> RechercherAgentsAsync(AgentRechercheDto recherche, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.RechercherAgentsAsync(recherche, ct);
    }

    public async Task<IReadOnlyList<CompetenceDto>> ListerCompetencesAsync(CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.ListerCompetencesAsync(ct);
    }

    public async Task<AgentDto?> ObtenirAgentAsync(Guid id, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.ObtenirAgentAsync(id, ct);
    }

    /// <summary>Historique des rattachements, du plus recent au plus ancien.</summary>
    public async Task<IReadOnlyList<RattachementDto>> ListerRattachementsAsync(Guid agentId, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return [.. (await api.ListerRattachementsAsync(agentId, ct)).OrderByDescending(r => r.DateDebut)];
    }

    public async Task<IReadOnlyList<AbsenceDto>> ListerAbsencesAsync(Guid agentId, int annee, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return [.. (await api.ListerAbsencesAsync(agentId, annee, ct)).OrderBy(a => a.DateDebut)];
    }

    public async Task<AgentDto?> MuterAsync(Guid agentId, uint version, FormulaireMutation f, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.MuterAgentAsync(agentId, f.VersDto(version), ct);
    }

    public async Task DefinirCompetenceAsync(Guid agentId, Guid competenceId, short niveau, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        await api.DefinirCompetenceAsync(agentId, competenceId, new DefinirCompetenceDto(niveau), ct);
    }

    public async Task RetirerCompetenceAsync(Guid agentId, Guid competenceId, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        await api.RetirerCompetenceAsync(agentId, competenceId, ct);
    }

    public async Task<EntiteOrganisationnelleDto?> CreerAsync(FormulaireEntite f, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.CreerEntiteAsync(f.VersDto(), ct);
    }

    public async Task<EntiteOrganisationnelleDto?> DeplacerAsync(FormulaireDeplacement f, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.DeplacerEntiteAsync(f.Entite.Id, f.VersDto(), ct);
    }

    public async Task<EntiteOrganisationnelleDto?> NommerAsync(FormulaireNomination f, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.NommerResponsableAsync(f.Entite.Id, f.VersDto(), ct);
    }

    public async Task<EntiteOrganisationnelleDto?> DesactiverAsync(EntiteOrganisationnelleDto entite, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.DesactiverEntiteAsync(entite.Id, new VersionEntiteDto(entite.Version), ct);
    }

    public async Task<IReadOnlyList<DelegationDto>> ListerDelegationsAsync(CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.ListerDelegationsAsync(ct);
    }

    public async Task<DelegationDto?> CreerDelegationAsync(FormulaireDelegation f, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.CreerDelegationAsync(f.VersDto(), ct);
    }

    public async Task RevoquerDelegationAsync(Guid id, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        await api.RevoquerDelegationAsync(id, ct);
    }

    public async Task<AbsenceDto?> DeclarerAbsenceAsync(FormulaireAbsence f, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.DeclarerAbsenceAsync(f.VersDto(), ct);
    }

    public async Task SupprimerAbsenceAsync(Guid id, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        await api.SupprimerAbsenceAsync(id, ct);
    }

    public async Task<IReadOnlyList<JourFerieDto>> ListerJoursFeriesAsync(int annee, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return [.. (await api.ListerJoursFeriesAsync(annee, ct)).OrderBy(j => j.DateFerie)];
    }

    public async Task<JourFerieDto?> DefinirJourFerieAsync(FormulaireJourFerie f, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.DefinirJourFerieAsync(f.VersDto(), ct);
    }

    public async Task SupprimerJourFerieAsync(Guid id, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        await api.SupprimerJourFerieAsync(id, ct);
    }
}
