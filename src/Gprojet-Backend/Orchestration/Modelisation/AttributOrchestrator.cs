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

/// <summary>Cas d'usage des attributs d'une entité ou d'une association du modèle (propriétaire unique : celui de la route).</summary>
public sealed class AttributOrchestrator(
    IModeleRepository modeles,
    IProjetRepository projets,
    IPerimetreCourant perimetre,
    ICurrentUser utilisateur,
    IHorloge horloge,
    IUnitOfWork unite,
    IAttributService service,
    IValidator<SaisieAttributDto> validateur)
    : OrchestrateurModelisation(modeles, projets, perimetre, utilisateur, horloge, unite)
{
    public async Task<IReadOnlyList<AttributDto>> ListerDeEntiteAsync(Guid projetId, Guid modeleId, Guid entiteId, CancellationToken ct = default)
    {
        await LireModeleAsync(projetId, modeleId, ct);
        _ = Trouve(await Modeles.ObtenirEntiteAsync(modeleId, entiteId, ct), "Entité");
        return [.. (await Modeles.ListerAttributsEntiteAsync(entiteId, ct)).Select(ModelisationMapper.VersDto)];
    }

    public async Task<IReadOnlyList<AttributDto>> ListerDeAssociationAsync(Guid projetId, Guid modeleId, Guid associationId, CancellationToken ct = default)
    {
        await LireModeleAsync(projetId, modeleId, ct);
        _ = Trouve(await Modeles.ObtenirAssociationAsync(modeleId, associationId, ct), "Association");
        return [.. (await Modeles.ListerAttributsAssociationAsync(associationId, ct)).Select(ModelisationMapper.VersDto)];
    }

    public Task<AttributDto> CreerPourEntiteAsync(Guid projetId, Guid modeleId, Guid entiteId, SaisieAttributDto dto, CancellationToken ct = default) =>
        CreerAsync(projetId, modeleId, dto, async (_, t) => (Trouve(await Modeles.ObtenirEntiteAsync(modeleId, entiteId, t), "Entité"), null), ct);

    public Task<AttributDto> CreerPourAssociationAsync(Guid projetId, Guid modeleId, Guid associationId, SaisieAttributDto dto, CancellationToken ct = default) =>
        CreerAsync(projetId, modeleId, dto, async (_, t) => (null, Trouve(await Modeles.ObtenirAssociationAsync(modeleId, associationId, t), "Association")), ct);

    public Task<AttributDto> ModifierDeEntiteAsync(Guid projetId, Guid modeleId, Guid entiteId, Guid attributId, SaisieAttributDto dto, CancellationToken ct = default) =>
        ModifierAsync(projetId, modeleId, dto, async t => (await ChargerEntiteAsync(modeleId, entiteId, attributId, t)).Attribut, ct);

    public Task<AttributDto> ModifierDeAssociationAsync(Guid projetId, Guid modeleId, Guid associationId, Guid attributId, SaisieAttributDto dto, CancellationToken ct = default) =>
        ModifierAsync(projetId, modeleId, dto, async t => (await ChargerAssociationAsync(modeleId, associationId, attributId, t)).Attribut, ct);

    public Task SupprimerDeEntiteAsync(Guid projetId, Guid modeleId, Guid entiteId, Guid attributId, CancellationToken ct = default) =>
        EcrireAsync(projetId, modeleId, async (c, t) =>
        {
            var (entite, attribut) = await ChargerEntiteAsync(modeleId, entiteId, attributId, t);
            await service.SupprimerAsync(c, entite, attribut, t);
        }, ct);

    public Task SupprimerDeAssociationAsync(Guid projetId, Guid modeleId, Guid associationId, Guid attributId, CancellationToken ct = default) =>
        EcrireAsync(projetId, modeleId, async (c, t) =>
        {
            var (_, attribut) = await ChargerAssociationAsync(modeleId, associationId, attributId, t);
            await service.SupprimerAsync(c, null, attribut, t);
        }, ct);

    private async Task<AttributDto> CreerAsync(
        Guid projetId, Guid modeleId, SaisieAttributDto dto,
        Func<ContexteEcriture, CancellationToken, Task<(Entite? Entite, Association? Association)>> proprietaire, CancellationToken ct)
    {
        await validateur.ValidateAndThrowAsync(dto, ct);
        var attribut = await EcrireRetourAsync(projetId, modeleId, async (c, t) =>
        {
            var (entite, association) = await proprietaire(c, t);
            var neuf = new Attribut();
            SaisieModelisationMapper.Appliquer(dto, neuf);
            await service.CreerAsync(c, entite, association, neuf, t);
            return neuf;
        }, ct);
        return ModelisationMapper.VersDto(attribut);
    }

    private async Task<AttributDto> ModifierAsync(
        Guid projetId, Guid modeleId, SaisieAttributDto dto, Func<CancellationToken, Task<Attribut>> charger, CancellationToken ct)
    {
        await validateur.ValidateAndThrowAsync(dto, ct);
        var attribut = await EcrireRetourAsync(projetId, modeleId, async (c, t) =>
        {
            var existant = await charger(t);
            Modeles.AppliquerVersionAttendue(existant, dto.Version);
            SaisieModelisationMapper.Appliquer(dto, existant);
            await service.ModifierAsync(c, existant, t);
            return existant;
        }, ct);
        return ModelisationMapper.VersDto(attribut);
    }

    private async Task<(Entite? Entite, Attribut Attribut)> ChargerEntiteAsync(Guid modeleId, Guid entiteId, Guid attributId, CancellationToken ct)
    {
        var entite = Trouve(await Modeles.ObtenirEntiteAsync(modeleId, entiteId, ct), "Entité");
        return (entite, Trouve(await Modeles.ObtenirAttributEntiteAsync(entiteId, attributId, ct), "Attribut"));
    }

    private async Task<(Association? Association, Attribut Attribut)> ChargerAssociationAsync(Guid modeleId, Guid associationId, Guid attributId, CancellationToken ct)
    {
        var association = Trouve(await Modeles.ObtenirAssociationAsync(modeleId, associationId, ct), "Association");
        return (association, Trouve(await Modeles.ObtenirAttributAssociationAsync(associationId, attributId, ct), "Attribut"));
    }
}
