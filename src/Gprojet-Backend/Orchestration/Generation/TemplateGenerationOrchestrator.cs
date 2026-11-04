using FluentValidation;
using Gprojet.Backend.Common;
using Gprojet.Backend.Contracts.Generation;
using Gprojet.Backend.Mapping.Generation;
using Gprojet.Backend.Orchestration.Modelisation;
using Gprojet.Backend.Repositories;
using Gprojet.Backend.Repositories.Modelisation;
using Gprojet.Backend.Repositories.Projets;
using Gprojet.Backend.Services.Generation;

namespace Gprojet.Backend.Orchestration.Generation;

/// <summary>
/// Personnalisation des templates d'un projet. Lecture dans le périmètre (404 sinon) ; enregistrement et restauration avec le droit d'écriture du
/// suivi (403 / 422) et le jeton de version (409). Un template invalide (rendu d'essai en erreur) n'est pas enregistré : ses erreurs, avec
/// ligne et colonne, sont rendues dans <see cref="EnregistrementTemplateDto"/>.
/// </summary>
public sealed class TemplateGenerationOrchestrator(
    IModeleRepository modeles,
    IProjetRepository projets,
    IPerimetreCourant perimetre,
    ICurrentUser utilisateur,
    IHorloge horloge,
    IUnitOfWork unite,
    ITemplateGenerationService service,
    IValidator<SaisieTemplateGenerationDto> validateur)
    : OrchestrateurModelisation(modeles, projets, perimetre, utilisateur, horloge, unite)
{
    public async Task<IReadOnlyList<TemplateGenerationResumeDto>> ListerAsync(Guid projetId, CancellationToken ct = default)
    {
        await ExigerProjetVisibleAsync(projetId, ct);
        return [.. (await service.ListerAsync(projetId, ct)).Select(TemplateGenerationMapper.VersResume)];
    }

    public async Task<TemplateGenerationDto> ObtenirAsync(Guid projetId, string nom, CancellationToken ct = default)
    {
        await ExigerProjetVisibleAsync(projetId, ct);
        return TemplateGenerationMapper.VersDto(Trouve(await service.ObtenirAsync(projetId, nom, ct), "Template"));
    }

    public async Task<EnregistrementTemplateDto> EnregistrerAsync(Guid projetId, string nom, SaisieTemplateGenerationDto dto, CancellationToken ct = default)
    {
        await validateur.ValidateAndThrowAsync(dto, ct);
        var resultat = await EcrireRetourAsync(projetId, null,
            (c, t) => service.EnregistrerAsync(c, nom, dto.CheminSortie, dto.Contenu, dto.Version, t), ct);
        return resultat.EstReussi // projeté après la validation, qui rafraîchit le jeton de concurrence
            ? new EnregistrementTemplateDto(TemplateGenerationMapper.VersDto(resultat.Surcharge!, embarque: true), null)
            : new EnregistrementTemplateDto(null, GenerationMapper.VersDto(resultat.Erreurs));
    }

    public Task RestaurerAsync(Guid projetId, string nom, CancellationToken ct = default) =>
        EcrireAsync(projetId, null, (c, t) => service.RestaurerAsync(c, nom, t), ct);
}
