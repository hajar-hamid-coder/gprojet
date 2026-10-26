using Gprojet.Backend.Contracts.Projets;
using Gprojet.Front.Api;
using Gprojet.Front.Models.Projets;

namespace Gprojet.Front.Services;

/// <summary>Logique d'écran de l'administration des types de projet et de leurs modèles de phases. Les erreurs d'API (<see cref="ApiException"/>) remontent à la page.</summary>
public sealed class TypesProjetService(TypesProjetApiClient api, ChargementService chargement)
{
    public async Task<IReadOnlyList<TypeProjetDto>> ListerAsync(CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.ListerAsync(ct);
    }

    public async Task<TypeProjetDto?> CreerAsync(FormulaireTypeProjet f, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.CreerAsync(f.VersCreation(), ct);
    }

    public async Task<TypeProjetDto?> ModifierAsync(Guid id, uint version, FormulaireTypeProjet f, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.ModifierAsync(id, f.VersModification(version), ct);
    }

    public async Task SupprimerAsync(Guid id, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        await api.SupprimerAsync(id, ct);
    }

    public async Task<IReadOnlyList<ModelePhaseDto>> ListerModelesAsync(Guid typeId, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return [.. (await api.ListerModelesAsync(typeId, ct)).OrderBy(m => m.Ordre)];
    }

    public async Task<ModelePhaseDto?> AjouterModeleAsync(Guid typeId, FormulaireModelePhase f, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.AjouterModeleAsync(typeId, f.VersDto(0), ct);
    }

    public async Task<ModelePhaseDto?> ModifierModeleAsync(Guid typeId, Guid modeleId, uint version, FormulaireModelePhase f, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.ModifierModeleAsync(typeId, modeleId, f.VersDto(version), ct);
    }

    public async Task SupprimerModeleAsync(Guid typeId, Guid modeleId, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        await api.SupprimerModeleAsync(typeId, modeleId, ct);
    }

    /// <summary>Déplace le modèle d'un cran (-1 vers le haut, +1 vers le bas) et renvoie la liste réordonnée par le serveur.</summary>
    public async Task<IReadOnlyList<ModelePhaseDto>> DeplacerModeleAsync(Guid typeId, IReadOnlyList<ModelePhaseDto> modeles, Guid modeleId, int sens, CancellationToken ct = default)
    {
        var ids = modeles.Select(m => m.Id).ToList();
        var i = ids.IndexOf(modeleId);
        var j = i + sens;
        if (i < 0 || j < 0 || j >= ids.Count)
        {
            return modeles;
        }

        (ids[i], ids[j]) = (ids[j], ids[i]);
        using var _ = chargement.Demarrer();
        return [.. (await api.ReordonnerAsync(typeId, new ReordonnerModelesPhasesDto(ids), ct)).OrderBy(m => m.Ordre)];
    }
}
