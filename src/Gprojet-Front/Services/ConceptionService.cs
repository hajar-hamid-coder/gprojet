using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Contracts.Conception;
using Gprojet.Backend.Contracts.Modelisation;
using Gprojet.Front.Api;
using Gprojet.Front.Models.Conception;

namespace Gprojet.Front.Services;

/// <summary>
/// Écrans de conception (inventaire, fiche, parcours) : droits, périmètre, héritage des contraintes et ordre des champs sont ceux du serveur ;
/// les erreurs d'API remontent à l'appelant. Les entités et attributs proposés viennent des modèles du projet (lecture).
/// </summary>
public sealed class ConceptionService(ConceptionApiClient api, ModelisationApiClient modeles, ChargementService chargement)
{
    public async Task<PageDto<EcranDto>> ListerAsync(Guid projetId, TypeDeEcran? type, StatutDeEcran? statut, string? recherche, int page, int taille, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.ListerAsync(projetId, type, statut, recherche, page, taille, ct);
    }

    public async Task<ArborescenceEcransDto> ArborescenceAsync(Guid projetId, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.ArborescenceAsync(projetId, ct);
    }

    public async Task<FicheEcranDto> ObtenirAsync(Guid projetId, Guid ecranId, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.ObtenirAsync(projetId, ecranId, ct) ?? throw new ApiException(404);
    }

    public async Task<FicheEcranDto> EnregistrerEcranAsync(Guid projetId, Guid? ecranId, FormulaireEcran f, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await (ecranId is { } id ? api.ModifierAsync(projetId, id, f.VersDto(), ct) : api.CreerAsync(projetId, f.VersDto(), ct)) ?? throw new ApiException(404);
    }

    public async Task SupprimerEcranAsync(Guid projetId, Guid ecranId, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        await api.SupprimerAsync(projetId, ecranId, ct);
    }

    public async Task<FicheEcranDto> EnregistrerChampAsync(Guid projetId, Guid ecranId, Guid? champId, FormulaireChamp f, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await (champId is { } id ? api.ModifierChampAsync(projetId, ecranId, id, f.VersDto(), ct) : api.AjouterChampAsync(projetId, ecranId, f.VersDto(), ct)) ?? throw new ApiException(404);
    }

    public async Task<FicheEcranDto> SupprimerChampAsync(Guid projetId, Guid ecranId, Guid champId, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        await api.SupprimerChampAsync(projetId, ecranId, champId, ct);
        return await api.ObtenirAsync(projetId, ecranId, ct) ?? throw new ApiException(404);
    }

    public async Task<FicheEcranDto> ReordonnerChampsAsync(Guid projetId, Guid ecranId, IReadOnlyList<Guid> champIds, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.ReordonnerChampsAsync(projetId, ecranId, champIds, ct) ?? throw new ApiException(404);
    }

    public async Task<FicheEcranDto> CreerChampsDepuisEntiteAsync(Guid projetId, Guid ecranId, Guid entiteId, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.CreerChampsDepuisEntiteAsync(projetId, ecranId, entiteId, ct) ?? throw new ApiException(404);
    }

    public async Task<FicheEcranDto> EnregistrerActionAsync(Guid projetId, Guid ecranId, Guid? actionId, FormulaireAction f, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await (actionId is { } id ? api.ModifierActionAsync(projetId, ecranId, id, f.VersDto(), ct) : api.AjouterActionAsync(projetId, ecranId, f.VersDto(), ct)) ?? throw new ApiException(404);
    }

    public async Task<FicheEcranDto> SupprimerActionAsync(Guid projetId, Guid ecranId, Guid actionId, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        await api.SupprimerActionAsync(projetId, ecranId, actionId, ct);
        return await api.ObtenirAsync(projetId, ecranId, ct) ?? throw new ApiException(404);
    }

    /// <summary>Entités de tous les modèles du projet (libellé « Entité — Modèle vN »).</summary>
    public async Task<IReadOnlyList<OptionEntite>> ListerEntitesAsync(Guid projetId, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        List<OptionEntite> options = [];
        foreach (var m in (await modeles.ListerModelesAsync(projetId, ct)).OrderByDescending(m => m.NumeroVersion))
        {
            options.AddRange((await modeles.ListerEntitesAsync(projetId, m.Id, ct)).Select(e => new OptionEntite(m.Id, e.Id, $"{e.LibelleUi ?? e.Nom} ({m.Nom} v{m.NumeroVersion})")));
        }

        return options;
    }

    public async Task<IReadOnlyList<AttributDto>> ListerAttributsAsync(Guid projetId, Guid modeleId, Guid entiteId, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await modeles.ListerAttributsAsync(projetId, modeleId, entiteId, ct);
    }
}
