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

/// <summary>Cas d'usage des associations d'un modèle et de leurs pattes.</summary>
public sealed class AssociationOrchestrator(
    IModeleRepository modeles,
    IProjetRepository projets,
    IPerimetreCourant perimetre,
    ICurrentUser utilisateur,
    IHorloge horloge,
    IUnitOfWork unite,
    IAssociationService service,
    IValidator<SaisieAssociationDto> validateurAssociation,
    IValidator<SaisiePatteDto> validateurPatte)
    : OrchestrateurModelisation(modeles, projets, perimetre, utilisateur, horloge, unite)
{
    public async Task<IReadOnlyList<AssociationDto>> ListerAsync(Guid projetId, Guid modeleId, CancellationToken ct = default)
    {
        await LireModeleAsync(projetId, modeleId, ct);
        return [.. (await Modeles.ListerAssociationsAsync(modeleId, ct)).Select(ModelisationMapper.VersDto)];
    }

    public async Task<AssociationDto> ObtenirAsync(Guid projetId, Guid modeleId, Guid associationId, CancellationToken ct = default)
    {
        await LireModeleAsync(projetId, modeleId, ct);
        return ModelisationMapper.VersDto(Trouve(await Modeles.ObtenirAssociationAsync(modeleId, associationId, ct), "Association"));
    }

    public async Task<AssociationDto> CreerAsync(Guid projetId, Guid modeleId, SaisieAssociationDto dto, CancellationToken ct = default)
    {
        await validateurAssociation.ValidateAndThrowAsync(dto, ct);
        var association = await EcrireRetourAsync(projetId, modeleId, async (c, t) =>
        {
            var neuve = new Association();
            SaisieModelisationMapper.Appliquer(dto, neuve);
            await service.CreerAsync(c, neuve, t);
            return neuve;
        }, ct);
        return ModelisationMapper.VersDto(association);
    }

    public async Task<AssociationDto> ModifierAsync(Guid projetId, Guid modeleId, Guid associationId, SaisieAssociationDto dto, CancellationToken ct = default)
    {
        await validateurAssociation.ValidateAndThrowAsync(dto, ct);
        var association = await EcrireRetourAsync(projetId, modeleId, async (c, t) =>
        {
            var existante = Trouve(await Modeles.ObtenirAssociationAsync(modeleId, associationId, t), "Association");
            Modeles.AppliquerVersionAttendue(existante, dto.Version);
            SaisieModelisationMapper.Appliquer(dto, existante);
            await service.ModifierAsync(c, existante, t);
            return existante;
        }, ct);
        return ModelisationMapper.VersDto(association);
    }

    public Task SupprimerAsync(Guid projetId, Guid modeleId, Guid associationId, CancellationToken ct = default) =>
        EcrireAsync(projetId, modeleId, async (c, t) =>
            await service.SupprimerAsync(c, Trouve(await Modeles.ObtenirAssociationAsync(modeleId, associationId, t), "Association"), t), ct);

    public async Task<PatteDto> AjouterPatteAsync(Guid projetId, Guid modeleId, Guid associationId, SaisiePatteDto dto, CancellationToken ct = default)
    {
        await validateurPatte.ValidateAndThrowAsync(dto, ct);
        var patte = await EcrireRetourAsync(projetId, modeleId, async (c, t) =>
        {
            var association = Trouve(await Modeles.ObtenirAssociationAsync(modeleId, associationId, t), "Association");
            var neuve = new Patte();
            SaisieModelisationMapper.Appliquer(dto, neuve);
            await service.AjouterPatteAsync(c, association, neuve, t);
            return neuve;
        }, ct);
        return ModelisationMapper.VersDto(patte);
    }

    public async Task<PatteDto> ModifierPatteAsync(Guid projetId, Guid modeleId, Guid associationId, Guid patteId, SaisiePatteDto dto, CancellationToken ct = default)
    {
        await validateurPatte.ValidateAndThrowAsync(dto, ct);
        var patte = await EcrireRetourAsync(projetId, modeleId, async (c, t) =>
        {
            var association = Trouve(await Modeles.ObtenirAssociationAsync(modeleId, associationId, t), "Association");
            var existante = Trouve(association.Pattes.FirstOrDefault(p => p.Id == patteId), "Patte");
            Modeles.AppliquerVersionAttendue(existante, dto.Version);
            SaisieModelisationMapper.Appliquer(dto, existante);
            await service.ModifierPatteAsync(c, association, existante, t);
            return existante;
        }, ct);
        return ModelisationMapper.VersDto(patte);
    }

    public Task SupprimerPatteAsync(Guid projetId, Guid modeleId, Guid associationId, Guid patteId, CancellationToken ct = default) =>
        EcrireAsync(projetId, modeleId, async (c, t) =>
        {
            var association = Trouve(await Modeles.ObtenirAssociationAsync(modeleId, associationId, t), "Association");
            await service.SupprimerPatteAsync(c, Trouve(association.Pattes.FirstOrDefault(p => p.Id == patteId), "Patte"), t);
        }, ct);
}
