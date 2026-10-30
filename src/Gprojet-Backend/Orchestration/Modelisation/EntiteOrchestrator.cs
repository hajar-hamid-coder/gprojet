using FluentValidation;
using Gprojet.Backend.Common;
using Gprojet.Backend.Contracts.Modelisation;
using Gprojet.Backend.Entities.Modelisation;
using Gprojet.Backend.Mapping.Modelisation;
using Gprojet.Backend.Repositories;
using Gprojet.Backend.Repositories.Modelisation;
using Gprojet.Backend.Repositories.Projets;
using Gprojet.Backend.Services.Modelisation;

namespace Gprojet.Backend.Orchestration.Modelisation;

/// <summary>Cas d'usage des entités d'un modèle.</summary>
public sealed class EntiteOrchestrator(
    IModeleRepository modeles,
    IProjetRepository projets,
    IPerimetreCourant perimetre,
    ICurrentUser utilisateur,
    IHorloge horloge,
    IUnitOfWork unite,
    IEntiteService service,
    IValidator<SaisieEntiteDto> validateur)
    : OrchestrateurModelisation(modeles, projets, perimetre, utilisateur, horloge, unite)
{
    public async Task<IReadOnlyList<EntiteDto>> ListerAsync(Guid projetId, Guid modeleId, Guid? moduleId, CancellationToken ct = default)
    {
        await LireModeleAsync(projetId, modeleId, ct);
        return [.. (await Modeles.ListerEntitesAsync(modeleId, moduleId, ct)).Select(ModelisationMapper.VersDto)];
    }

    public async Task<EntiteDto> ObtenirAsync(Guid projetId, Guid modeleId, Guid entiteId, CancellationToken ct = default)
    {
        await LireModeleAsync(projetId, modeleId, ct);
        return ModelisationMapper.VersDto(Trouve(await Modeles.ObtenirEntiteAsync(modeleId, entiteId, ct), "Entité"));
    }

    public async Task<EntiteDto> CreerAsync(Guid projetId, Guid modeleId, SaisieEntiteDto dto, CancellationToken ct = default)
    {
        await validateur.ValidateAndThrowAsync(dto, ct);
        var entite = await EcrireRetourAsync(projetId, modeleId, async (c, t) =>
        {
            var neuve = new Entite();
            SaisieModelisationMapper.Appliquer(dto, neuve);
            await service.CreerAsync(c, neuve, t);
            return neuve;
        }, ct);
        return ModelisationMapper.VersDto(entite);
    }

    public async Task<EntiteDto> ModifierAsync(Guid projetId, Guid modeleId, Guid entiteId, SaisieEntiteDto dto, CancellationToken ct = default)
    {
        await validateur.ValidateAndThrowAsync(dto, ct);
        var entite = await EcrireRetourAsync(projetId, modeleId, async (c, t) =>
        {
            var existante = Trouve(await Modeles.ObtenirEntiteAsync(modeleId, entiteId, t), "Entité");
            Modeles.AppliquerVersionAttendue(existante, dto.Version);
            SaisieModelisationMapper.Appliquer(dto, existante);
            await service.ModifierAsync(c, existante, t);
            return existante;
        }, ct);
        return ModelisationMapper.VersDto(entite);
    }

    public Task SupprimerAsync(Guid projetId, Guid modeleId, Guid entiteId, CancellationToken ct = default) =>
        EcrireAsync(projetId, modeleId, async (c, t) =>
            await service.SupprimerAsync(c, Trouve(await Modeles.ObtenirEntiteCompleteAsync(modeleId, entiteId, t), "Entité"), t), ct);
}
