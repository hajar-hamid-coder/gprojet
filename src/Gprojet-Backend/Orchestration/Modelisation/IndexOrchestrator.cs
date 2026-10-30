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

/// <summary>Cas d'usage des index d'une entité et de leurs attributs.</summary>
public sealed class IndexOrchestrator(
    IModeleRepository modeles,
    IProjetRepository projets,
    IPerimetreCourant perimetre,
    ICurrentUser utilisateur,
    IHorloge horloge,
    IUnitOfWork unite,
    IIndexService service,
    IValidator<SaisieIndexDto> validateurIndex,
    IValidator<SaisieIndexAttributDto> validateurLigne)
    : OrchestrateurModelisation(modeles, projets, perimetre, utilisateur, horloge, unite)
{
    public async Task<IReadOnlyList<IndexDto>> ListerAsync(Guid projetId, Guid modeleId, Guid entiteId, CancellationToken ct = default)
    {
        await LireModeleAsync(projetId, modeleId, ct);
        _ = Trouve(await Modeles.ObtenirEntiteAsync(modeleId, entiteId, ct), "Entité");
        return [.. (await Modeles.ListerIndexAsync(entiteId, ct)).Select(ModelisationMapper.VersDto)];
    }

    public async Task<IndexDto> CreerAsync(Guid projetId, Guid modeleId, Guid entiteId, SaisieIndexDto dto, CancellationToken ct = default)
    {
        await validateurIndex.ValidateAndThrowAsync(dto, ct);
        var index = await EcrireRetourAsync(projetId, modeleId, async (c, t) =>
        {
            var entite = Trouve(await Modeles.ObtenirEntiteAsync(modeleId, entiteId, t), "Entité");
            var neuf = new IndexEntite();
            SaisieModelisationMapper.Appliquer(dto, neuf);
            await service.CreerAsync(c, entite, neuf, t);
            return neuf;
        }, ct);
        return ModelisationMapper.VersDto(index);
    }

    public async Task<IndexDto> ModifierAsync(Guid projetId, Guid modeleId, Guid entiteId, Guid indexId, SaisieIndexDto dto, CancellationToken ct = default)
    {
        await validateurIndex.ValidateAndThrowAsync(dto, ct);
        var index = await EcrireRetourAsync(projetId, modeleId, async (c, t) =>
        {
            var existant = await ChargerAsync(modeleId, entiteId, indexId, t);
            Modeles.AppliquerVersionAttendue(existant, dto.Version);
            SaisieModelisationMapper.Appliquer(dto, existant);
            await service.ModifierAsync(c, existant, t);
            return existant;
        }, ct);
        return ModelisationMapper.VersDto(index);
    }

    public Task SupprimerAsync(Guid projetId, Guid modeleId, Guid entiteId, Guid indexId, CancellationToken ct = default) =>
        EcrireAsync(projetId, modeleId, async (c, t) => await service.SupprimerAsync(c, await ChargerAsync(modeleId, entiteId, indexId, t), t), ct);

    public async Task<IndexAttributDto> AjouterAttributAsync(Guid projetId, Guid modeleId, Guid entiteId, Guid indexId, SaisieIndexAttributDto dto, CancellationToken ct = default)
    {
        await validateurLigne.ValidateAndThrowAsync(dto, ct);
        var ligne = await EcrireRetourAsync(projetId, modeleId, async (c, t) =>
        {
            var index = await ChargerAsync(modeleId, entiteId, indexId, t);
            var neuve = new IndexAttribut();
            SaisieModelisationMapper.Appliquer(dto, neuve);
            await service.AjouterAttributAsync(c, index, neuve, t);
            return neuve;
        }, ct);
        return ModelisationMapper.VersDto(ligne);
    }

    public async Task<IndexAttributDto> ModifierAttributAsync(Guid projetId, Guid modeleId, Guid entiteId, Guid indexId, Guid ligneId, SaisieIndexAttributDto dto, CancellationToken ct = default)
    {
        await validateurLigne.ValidateAndThrowAsync(dto, ct);
        var ligne = await EcrireRetourAsync(projetId, modeleId, async (c, t) =>
        {
            var index = await ChargerAsync(modeleId, entiteId, indexId, t);
            var existante = Trouve(index.IndexAttributs.FirstOrDefault(l => l.Id == ligneId), "Attribut d'index");
            Modeles.AppliquerVersionAttendue(existante, dto.Version);
            SaisieModelisationMapper.Appliquer(dto, existante);
            await service.ModifierAttributAsync(c, index, existante, t);
            return existante;
        }, ct);
        return ModelisationMapper.VersDto(ligne);
    }

    public Task SupprimerAttributAsync(Guid projetId, Guid modeleId, Guid entiteId, Guid indexId, Guid ligneId, CancellationToken ct = default) =>
        EcrireAsync(projetId, modeleId, async (c, t) =>
        {
            var index = await ChargerAsync(modeleId, entiteId, indexId, t);
            await service.SupprimerAttributAsync(c, Trouve(index.IndexAttributs.FirstOrDefault(l => l.Id == ligneId), "Attribut d'index"), t);
        }, ct);

    /// <summary>Index d'une entité du modèle : l'entité est d'abord bornée au modèle.</summary>
    private async Task<IndexEntite> ChargerAsync(Guid modeleId, Guid entiteId, Guid indexId, CancellationToken ct)
    {
        _ = Trouve(await Modeles.ObtenirEntiteAsync(modeleId, entiteId, ct), "Entité");
        return Trouve(await Modeles.ObtenirIndexAsync(entiteId, indexId, ct), "Index");
    }
}
