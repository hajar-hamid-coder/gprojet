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

/// <summary>Cas d'usage des méthodes d'une entité et de leurs paramètres.</summary>
public sealed class MethodeOrchestrator(
    IModeleRepository modeles,
    IProjetRepository projets,
    IPerimetreCourant perimetre,
    ICurrentUser utilisateur,
    IHorloge horloge,
    IUnitOfWork unite,
    IMethodeService service,
    IValidator<SaisieMethodeDto> validateurMethode,
    IValidator<SaisieParametreMethodeDto> validateurParametre)
    : OrchestrateurModelisation(modeles, projets, perimetre, utilisateur, horloge, unite)
{
    public async Task<IReadOnlyList<MethodeDto>> ListerAsync(Guid projetId, Guid modeleId, Guid entiteId, CancellationToken ct = default)
    {
        await LireModeleAsync(projetId, modeleId, ct);
        _ = Trouve(await Modeles.ObtenirEntiteAsync(modeleId, entiteId, ct), "Entité");
        return [.. (await Modeles.ListerMethodesAsync(entiteId, ct)).Select(ModelisationMapper.VersDto)];
    }

    public async Task<MethodeDto> CreerAsync(Guid projetId, Guid modeleId, Guid entiteId, SaisieMethodeDto dto, CancellationToken ct = default)
    {
        await validateurMethode.ValidateAndThrowAsync(dto, ct);
        var methode = await EcrireRetourAsync(projetId, modeleId, async (c, t) =>
        {
            var entite = Trouve(await Modeles.ObtenirEntiteAsync(modeleId, entiteId, t), "Entité");
            var neuve = new Methode();
            SaisieModelisationMapper.Appliquer(dto, neuve);
            await service.CreerAsync(c, entite, neuve, t);
            return neuve;
        }, ct);
        return ModelisationMapper.VersDto(methode);
    }

    public async Task<MethodeDto> ModifierAsync(Guid projetId, Guid modeleId, Guid entiteId, Guid methodeId, SaisieMethodeDto dto, CancellationToken ct = default)
    {
        await validateurMethode.ValidateAndThrowAsync(dto, ct);
        var methode = await EcrireRetourAsync(projetId, modeleId, async (c, t) =>
        {
            var existante = await ChargerAsync(modeleId, entiteId, methodeId, t);
            Modeles.AppliquerVersionAttendue(existante, dto.Version);
            SaisieModelisationMapper.Appliquer(dto, existante);
            await service.ModifierAsync(c, existante, t);
            return existante;
        }, ct);
        return ModelisationMapper.VersDto(methode);
    }

    public Task SupprimerAsync(Guid projetId, Guid modeleId, Guid entiteId, Guid methodeId, CancellationToken ct = default) =>
        EcrireAsync(projetId, modeleId, async (c, t) => await service.SupprimerAsync(c, await ChargerAsync(modeleId, entiteId, methodeId, t), t), ct);

    public async Task<ParametreMethodeDto> AjouterParametreAsync(Guid projetId, Guid modeleId, Guid entiteId, Guid methodeId, SaisieParametreMethodeDto dto, CancellationToken ct = default)
    {
        await validateurParametre.ValidateAndThrowAsync(dto, ct);
        var parametre = await EcrireRetourAsync(projetId, modeleId, async (c, t) =>
        {
            var methode = await ChargerAsync(modeleId, entiteId, methodeId, t);
            var neuf = new ParametreMethode();
            SaisieModelisationMapper.Appliquer(dto, neuf);
            await service.AjouterParametreAsync(c, methode, neuf, t);
            return neuf;
        }, ct);
        return ModelisationMapper.VersDto(parametre);
    }

    public async Task<ParametreMethodeDto> ModifierParametreAsync(Guid projetId, Guid modeleId, Guid entiteId, Guid methodeId, Guid parametreId, SaisieParametreMethodeDto dto, CancellationToken ct = default)
    {
        await validateurParametre.ValidateAndThrowAsync(dto, ct);
        var parametre = await EcrireRetourAsync(projetId, modeleId, async (c, t) =>
        {
            var methode = await ChargerAsync(modeleId, entiteId, methodeId, t);
            var existant = Trouve(methode.ParametreMethodes.FirstOrDefault(p => p.Id == parametreId), "Paramètre");
            Modeles.AppliquerVersionAttendue(existant, dto.Version);
            SaisieModelisationMapper.Appliquer(dto, existant);
            await service.ModifierParametreAsync(c, methode, existant, t);
            return existant;
        }, ct);
        return ModelisationMapper.VersDto(parametre);
    }

    public Task SupprimerParametreAsync(Guid projetId, Guid modeleId, Guid entiteId, Guid methodeId, Guid parametreId, CancellationToken ct = default) =>
        EcrireAsync(projetId, modeleId, async (c, t) =>
        {
            var methode = await ChargerAsync(modeleId, entiteId, methodeId, t);
            await service.SupprimerParametreAsync(c, Trouve(methode.ParametreMethodes.FirstOrDefault(p => p.Id == parametreId), "Paramètre"), t);
        }, ct);

    /// <summary>Méthode d'une entité du modèle : l'entité est d'abord bornée au modèle.</summary>
    private async Task<Methode> ChargerAsync(Guid modeleId, Guid entiteId, Guid methodeId, CancellationToken ct)
    {
        _ = Trouve(await Modeles.ObtenirEntiteAsync(modeleId, entiteId, ct), "Entité");
        return Trouve(await Modeles.ObtenirMethodeAsync(entiteId, methodeId, ct), "Méthode");
    }
}
