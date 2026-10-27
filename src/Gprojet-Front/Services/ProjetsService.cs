using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Contracts.Projets;
using Gprojet.Front.Api;
using Gprojet.Front.Models.Projets;

namespace Gprojet.Front.Services;

/// <summary>Logique d'écran du portefeuille, de la création et de la fiche projet. Les erreurs d'API (<see cref="ApiException"/>) remontent à la page.</summary>
public sealed class ProjetsService(ProjetsApiClient api, ChargementService chargement)
{
    public const int TaillePage = 25;

    public async Task<PageDto<ProjetResumeDto>> RechercherAsync(ProjetRechercheDto recherche, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.RechercherAsync(recherche, ct);
    }

    public async Task<IReadOnlyList<EntiteCreationDto>> ListerEntitesCreationAsync(CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.ListerEntitesCreationAsync(ct);
    }

    public async Task<ProjetDto?> ObtenirAsync(Guid id, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.ObtenirAsync(id, ct);
    }

    public async Task<ProjetDto?> CreerAsync(FormulaireProjet f, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.CreerAsync(f.VersDto(), ct);
    }

    public async Task<FileAffectationDto> ObtenirFileAffectationAsync(CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.ObtenirFileAffectationAsync(ct);
    }

    /// <summary>Chaîne d'affectation en ordre chronologique (date d'affectation, puis date de réponse), quel que soit l'ordre de l'API.</summary>
    public async Task<IReadOnlyList<AffectationDto>> ListerAffectationsAsync(Guid id, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return [.. (await api.ListerAffectationsAsync(id, ct)).OrderBy(a => a.DateAffectation).ThenBy(a => a.DateReponse ?? DateTimeOffset.MaxValue)];
    }

    public async Task AffecterAsync(Guid id, FormulaireAffectation f, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        await api.AffecterAsync(id, f.VersAffecter(), ct);
    }

    public async Task AccepterAsync(Guid id, Guid affectationId, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        await api.AccepterAsync(id, affectationId, ct);
    }

    public async Task RenvoyerAsync(Guid id, Guid affectationId, string motif, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        await api.RenvoyerAsync(id, affectationId, new RenvoyerAffectationDto(motif.Trim()), ct);
    }

    public async Task AnnulerAsync(Guid id, Guid affectationId, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        await api.AnnulerAsync(id, affectationId, ct);
    }

    public async Task ReaffecterAsync(Guid id, Guid affectationId, FormulaireAffectation f, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        await api.ReaffecterAsync(id, affectationId, f.VersReaffecter(), ct);
    }

    public async Task<IReadOnlyList<MembreProjetDto>> ListerMembresAsync(Guid id, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.ListerMembresAsync(id, ct);
    }

    public async Task<IReadOnlyList<JalonDto>> ListerJalonsAsync(Guid id, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.ListerJalonsAsync(id, ct);
    }

    public async Task<IReadOnlyList<ElementRaidDto>> ListerRaidAsync(Guid id, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.ListerRaidAsync(id, ct);
    }

    public async Task<IReadOnlyList<HistoriqueProjetDto>> ListerHistoriqueAsync(Guid id, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.ListerHistoriqueAsync(id, ct);
    }

    public async Task<MembreProjetDto?> AjouterMembreAsync(Guid id, FormulaireMembre f, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.AjouterMembreAsync(id, f.VersAjout(), ct);
    }

    public async Task<MembreProjetDto?> ModifierMembreAsync(Guid id, Guid membreId, FormulaireMembre f, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.ModifierMembreAsync(id, membreId, f.VersModification(), ct);
    }

    public async Task RetirerMembreAsync(Guid id, Guid membreId, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        await api.RetirerMembreAsync(id, membreId, ct);
    }

    public async Task DesignerChefAsync(Guid id, Guid agentId, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        await api.DesignerChefAsync(id, new DesignerChefProjetDto(agentId), ct);
    }

    public async Task EnregistrerJalonAsync(Guid id, Guid? jalonId, FormulaireJalon f, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        if (jalonId is { } j)
        {
            await api.ModifierJalonAsync(id, j, f.VersDto(), ct);
        }
        else
        {
            await api.CreerJalonAsync(id, f.VersDto(), ct);
        }
    }

    public async Task SupprimerJalonAsync(Guid id, Guid jalonId, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        await api.SupprimerJalonAsync(id, jalonId, ct);
    }

    public async Task EnregistrerRaidAsync(Guid id, Guid? elementId, FormulaireRaid f, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        if (elementId is { } e)
        {
            await api.ModifierRaidAsync(id, e, f.VersDto(), ct);
        }
        else
        {
            await api.CreerRaidAsync(id, f.VersDto(), ct);
        }
    }

    public async Task SupprimerRaidAsync(Guid id, Guid elementId, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        await api.SupprimerRaidAsync(id, elementId, ct);
    }
}
