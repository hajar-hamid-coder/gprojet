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

/// <summary>Cas d'usage des énumérations d'un modèle et de leurs valeurs.</summary>
public sealed class EnumerationOrchestrator(
    IModeleRepository modeles,
    IProjetRepository projets,
    IPerimetreCourant perimetre,
    ICurrentUser utilisateur,
    IHorloge horloge,
    IUnitOfWork unite,
    IEnumerationService service,
    IValidator<SaisieEnumerationDto> validateurEnumeration,
    IValidator<SaisieValeurEnumerationDto> validateurValeur)
    : OrchestrateurModelisation(modeles, projets, perimetre, utilisateur, horloge, unite)
{
    public async Task<IReadOnlyList<EnumerationDto>> ListerAsync(Guid projetId, Guid modeleId, Guid? moduleId, CancellationToken ct = default)
    {
        await LireModeleAsync(projetId, modeleId, ct);
        return [.. (await Modeles.ListerEnumerationsAsync(modeleId, moduleId, ct)).Select(ModelisationMapper.VersDto)];
    }

    public async Task<EnumerationDto> ObtenirAsync(Guid projetId, Guid modeleId, Guid enumerationId, CancellationToken ct = default)
    {
        await LireModeleAsync(projetId, modeleId, ct);
        return ModelisationMapper.VersDto(Trouve(await Modeles.ObtenirEnumerationAsync(modeleId, enumerationId, ct), "Énumération"));
    }

    public async Task<EnumerationDto> CreerAsync(Guid projetId, Guid modeleId, SaisieEnumerationDto dto, CancellationToken ct = default)
    {
        await validateurEnumeration.ValidateAndThrowAsync(dto, ct);
        var enumeration = await EcrireRetourAsync(projetId, modeleId, async (c, t) =>
        {
            var neuve = new Enumeration();
            SaisieModelisationMapper.Appliquer(dto, neuve);
            await service.CreerAsync(c, neuve, t);
            return neuve;
        }, ct);
        return ModelisationMapper.VersDto(enumeration);
    }

    public async Task<EnumerationDto> ModifierAsync(Guid projetId, Guid modeleId, Guid enumerationId, SaisieEnumerationDto dto, CancellationToken ct = default)
    {
        await validateurEnumeration.ValidateAndThrowAsync(dto, ct);
        var enumeration = await EcrireRetourAsync(projetId, modeleId, async (c, t) =>
        {
            var existante = Trouve(await Modeles.ObtenirEnumerationAsync(modeleId, enumerationId, t), "Énumération");
            Modeles.AppliquerVersionAttendue(existante, dto.Version);
            SaisieModelisationMapper.Appliquer(dto, existante);
            await service.ModifierAsync(c, existante, t);
            return existante;
        }, ct);
        return ModelisationMapper.VersDto(enumeration);
    }

    public Task SupprimerAsync(Guid projetId, Guid modeleId, Guid enumerationId, CancellationToken ct = default) =>
        EcrireAsync(projetId, modeleId, async (c, t) =>
            await service.SupprimerAsync(c, Trouve(await Modeles.ObtenirEnumerationAsync(modeleId, enumerationId, t), "Énumération"), t), ct);

    public async Task<ValeurEnumerationDto> AjouterValeurAsync(Guid projetId, Guid modeleId, Guid enumerationId, SaisieValeurEnumerationDto dto, CancellationToken ct = default)
    {
        await validateurValeur.ValidateAndThrowAsync(dto, ct);
        var valeur = await EcrireRetourAsync(projetId, modeleId, async (c, t) =>
        {
            var enumeration = Trouve(await Modeles.ObtenirEnumerationAsync(modeleId, enumerationId, t), "Énumération");
            var neuve = new ValeurEnumeration();
            SaisieModelisationMapper.Appliquer(dto, neuve);
            await service.AjouterValeurAsync(c, enumeration, neuve, t);
            return neuve;
        }, ct);
        return ModelisationMapper.VersDto(valeur);
    }

    public async Task<ValeurEnumerationDto> ModifierValeurAsync(Guid projetId, Guid modeleId, Guid enumerationId, Guid valeurId, SaisieValeurEnumerationDto dto, CancellationToken ct = default)
    {
        await validateurValeur.ValidateAndThrowAsync(dto, ct);
        var valeur = await EcrireRetourAsync(projetId, modeleId, async (c, t) =>
        {
            var enumeration = Trouve(await Modeles.ObtenirEnumerationAsync(modeleId, enumerationId, t), "Énumération");
            var existante = Trouve(enumeration.ValeurEnumerations.FirstOrDefault(v => v.Id == valeurId), "Valeur");
            Modeles.AppliquerVersionAttendue(existante, dto.Version);
            SaisieModelisationMapper.Appliquer(dto, existante);
            await service.ModifierValeurAsync(c, enumeration, existante, t);
            return existante;
        }, ct);
        return ModelisationMapper.VersDto(valeur);
    }

    public Task SupprimerValeurAsync(Guid projetId, Guid modeleId, Guid enumerationId, Guid valeurId, CancellationToken ct = default) =>
        EcrireAsync(projetId, modeleId, async (c, t) =>
        {
            var enumeration = Trouve(await Modeles.ObtenirEnumerationAsync(modeleId, enumerationId, t), "Énumération");
            await service.SupprimerValeurAsync(c, Trouve(enumeration.ValeurEnumerations.FirstOrDefault(v => v.Id == valeurId), "Valeur"), t);
        }, ct);
}
