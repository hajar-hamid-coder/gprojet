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

/// <summary>Cas d'usage des modèles de domaine d'un projet (versions) et de leurs modules.</summary>
public sealed class ModeleOrchestrator(
    IModeleRepository modeles,
    IProjetRepository projets,
    IPerimetreCourant perimetre,
    ICurrentUser utilisateur,
    IHorloge horloge,
    IUnitOfWork unite,
    IModeleService service,
    IValidator<SaisieModeleDto> validateurModele,
    IValidator<SaisieModuleDto> validateurModule)
    : OrchestrateurModelisation(modeles, projets, perimetre, utilisateur, horloge, unite)
{
    public async Task<IReadOnlyList<ModeleDto>> ListerAsync(Guid projetId, CancellationToken ct = default)
    {
        await ExigerProjetVisibleAsync(projetId, ct);
        return [.. (await Modeles.ListerModelesAsync(projetId, ct)).Select(ModelisationMapper.VersDto)];
    }

    public async Task<ModeleDto> ObtenirAsync(Guid projetId, Guid modeleId, CancellationToken ct = default) =>
        ModelisationMapper.VersDto(await LireModeleAsync(projetId, modeleId, ct));

    /// <summary>Rapport de cohérence du modèle (lecture seule), trié par gravité, code puis élément.</summary>
    public async Task<IReadOnlyList<DefautCoherenceDto>> ControlerCoherenceAsync(Guid projetId, Guid modeleId, CancellationToken ct = default)
    {
        await ExigerProjetVisibleAsync(projetId, ct);
        var modele = await Modeles.ChargerModeleCompletAsync(projetId, modeleId, ct) ?? throw new IntrouvableException("Modèle introuvable.");
        return [.. ControleCoherence.Controler(modele).Select(ModelisationMapper.VersDto)];
    }

    /// <summary>Crée la version suivante du modèle du projet.</summary>
    public async Task<ModeleDto> CreerAsync(Guid projetId, SaisieModeleDto dto, CancellationToken ct = default)
    {
        await validateurModele.ValidateAndThrowAsync(dto, ct);
        var modele = await EcrireRetourAsync(projetId, null, async (c, t) =>
        {
            var neuf = new ModeleDomaine();
            SaisieModelisationMapper.Appliquer(dto, neuf);
            await service.CreerAsync(c, neuf, t);
            return neuf;
        }, ct);
        return ModelisationMapper.VersDto(modele);
    }

    public async Task<ModeleDto> ModifierAsync(Guid projetId, Guid modeleId, SaisieModeleDto dto, CancellationToken ct = default)
    {
        await validateurModele.ValidateAndThrowAsync(dto, ct);
        var modele = await EcrireRetourAsync(projetId, modeleId, async (c, t) =>
        {
            Modeles.AppliquerVersionAttendue(c.ModeleRequis, dto.Version);
            SaisieModelisationMapper.Appliquer(dto, c.ModeleRequis);
            await service.ModifierAsync(c, t);
            return c.ModeleRequis;
        }, ct);
        return ModelisationMapper.VersDto(modele);
    }

    public Task SupprimerAsync(Guid projetId, Guid modeleId, CancellationToken ct = default) =>
        EcrireAsync(projetId, modeleId, (c, t) => service.SupprimerAsync(c, t), ct);

    public async Task<IReadOnlyList<ModuleDto>> ListerModulesAsync(Guid projetId, Guid modeleId, CancellationToken ct = default)
    {
        await LireModeleAsync(projetId, modeleId, ct);
        return [.. (await Modeles.ListerModulesAsync(modeleId, ct)).Select(ModelisationMapper.VersDto)];
    }

    public async Task<ModuleDto> ObtenirModuleAsync(Guid projetId, Guid modeleId, Guid moduleId, CancellationToken ct = default)
    {
        await LireModeleAsync(projetId, modeleId, ct);
        return ModelisationMapper.VersDto(Trouve(await Modeles.ObtenirModuleAsync(modeleId, moduleId, ct), "Module"));
    }

    public async Task<ModuleDto> CreerModuleAsync(Guid projetId, Guid modeleId, SaisieModuleDto dto, CancellationToken ct = default)
    {
        await validateurModule.ValidateAndThrowAsync(dto, ct);
        var module = await EcrireRetourAsync(projetId, modeleId, async (c, t) =>
        {
            var neuf = new Module();
            SaisieModelisationMapper.Appliquer(dto, neuf);
            await service.CreerModuleAsync(c, neuf, t);
            return neuf;
        }, ct);
        return ModelisationMapper.VersDto(module);
    }

    public async Task<ModuleDto> ModifierModuleAsync(Guid projetId, Guid modeleId, Guid moduleId, SaisieModuleDto dto, CancellationToken ct = default)
    {
        await validateurModule.ValidateAndThrowAsync(dto, ct);
        var module = await EcrireRetourAsync(projetId, modeleId, async (c, t) =>
        {
            var existant = Trouve(await Modeles.ObtenirModuleAsync(modeleId, moduleId, t), "Module");
            Modeles.AppliquerVersionAttendue(existant, dto.Version);
            SaisieModelisationMapper.Appliquer(dto, existant);
            await service.ModifierModuleAsync(c, existant, t);
            return existant;
        }, ct);
        return ModelisationMapper.VersDto(module);
    }

    public Task SupprimerModuleAsync(Guid projetId, Guid modeleId, Guid moduleId, CancellationToken ct = default) =>
        EcrireAsync(projetId, modeleId, async (c, t) =>
            await service.SupprimerModuleAsync(c, Trouve(await Modeles.ObtenirModuleAsync(modeleId, moduleId, t), "Module"), t), ct);
}
