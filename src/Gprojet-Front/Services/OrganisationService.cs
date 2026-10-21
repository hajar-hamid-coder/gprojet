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
}
