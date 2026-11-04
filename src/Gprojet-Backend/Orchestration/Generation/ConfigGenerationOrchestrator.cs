using FluentValidation;
using Gprojet.Backend.Common;
using Gprojet.Backend.Contracts.Generation;
using Gprojet.Backend.Entities.Modelisation;
using Gprojet.Backend.Mapping.Generation;
using Gprojet.Backend.Orchestration.Modelisation;
using Gprojet.Backend.Repositories;
using Gprojet.Backend.Repositories.Modelisation;
using Gprojet.Backend.Repositories.Projets;
using Gprojet.Backend.Services.Generation;

namespace Gprojet.Backend.Orchestration.Generation;

/// <summary>
/// Configuration de génération d'un projet (stack, architecture, dépôt cible informatif, branche) : lecture dans le périmètre (404 sinon, valeurs
/// par défaut si rien n'est enregistré), enregistrement et réinitialisation avec le droit d'écriture du suivi (403 / 422) et le jeton de version (409).
/// </summary>
public sealed class ConfigGenerationOrchestrator(
    IModeleRepository modeles,
    IProjetRepository projets,
    IPerimetreCourant perimetre,
    ICurrentUser utilisateur,
    IHorloge horloge,
    IUnitOfWork unite,
    IConfigGenerationService service,
    IValidator<SaisieConfigGenerationDto> validateur)
    : OrchestrateurModelisation(modeles, projets, perimetre, utilisateur, horloge, unite)
{
    public async Task<ConfigGenerationDto> ObtenirAsync(Guid projetId, CancellationToken ct = default)
    {
        await ExigerProjetVisibleAsync(projetId, ct);
        return Dto(await service.LireAsync(projetId, ct), projetId);
    }

    public async Task<ConfigGenerationDto> EnregistrerAsync(Guid projetId, SaisieConfigGenerationDto dto, CancellationToken ct = default)
    {
        await validateur.ValidateAndThrowAsync(dto, ct);
        var config = await EcrireRetourAsync(projetId, null, (c, t) => service.EnregistrerAsync(c, SaisieConfigGenerationMapper.VersEntite(dto), dto.Version, t), ct);
        return ConfigGenerationMapper.VersDto(config);
    }

    public async Task<ConfigGenerationDto> ReinitialiserAsync(Guid projetId, CancellationToken ct = default) =>
        Dto(await EcrireRetourAsync(projetId, null, (c, t) => service.ReinitialiserAsync(c, t), ct), projetId);

    private static ConfigGenerationDto Dto(ConfigGeneration? config, Guid projetId) =>
        config is null
            ? ConfigGenerationMapper.VersDto(new ConfigGeneration { ProjetId = projetId }) with { Id = null }
            : ConfigGenerationMapper.VersDto(config);
}
