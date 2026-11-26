using FluentValidation;
using Gprojet.Backend.Common;
using Gprojet.Backend.Contracts.Securite;
using Gprojet.Backend.Entities.Securite;
using Gprojet.Backend.Mapping.Securite;
using Gprojet.Backend.Orchestration.Exigences;
using Gprojet.Backend.Repositories.Planification;
using Gprojet.Backend.Repositories.Securite;
using Gprojet.Backend.Services.Securite;

namespace Gprojet.Backend.Orchestration.Securite;

/// <summary>Cas d'usage des checklists de sécurité. Projet hors périmètre, phase ou checklist d'un autre projet : 404 ; règles : <see cref="IChecklistSecuriteService"/>.</summary>
public sealed class ChecklistSecuriteOrchestrator(
    AccesProjet acces,
    IChecklistSecuriteRepository checklists,
    IPhaseRepository phases,
    IChecklistSecuriteService service,
    IHorloge horloge,
    IValidator<SaisieChecklistSecuriteDto> validateurSaisie,
    IValidator<DeciderPointControleDto> validateurPoint)
{
    public async Task<IReadOnlyList<ChecklistSecuriteDto>> ListerAsync(Guid projetId, CancellationToken ct = default)
    {
        await acces.LireAsync(projetId, ct);
        return [.. (await checklists.ListerAsync(projetId, ct)).Select(ChecklistSecuriteMapper.VersDto)];
    }

    public async Task<ChecklistSecuriteDto> CreerAsync(Guid projetId, SaisieChecklistSecuriteDto dto, CancellationToken ct = default)
    {
        await validateurSaisie.ValidateAndThrowAsync(dto, ct);
        ChecklistSecurite? creee = null;
        await acces.EcrireAsync(projetId, async (projet, p, c) =>
        {
            var phase = dto.PhaseId is { } id ? await phases.ObtenirAsync(projetId, id, c) ?? throw new IntrouvableException("Phase introuvable.") : null;
            creee = await service.CreerAsync(projet, phase, ChecklistSecuriteMapper.VersEntite(dto.Referentiel), dto.Titre, p.AgentId, horloge.Aujourdhui, c);
        }, ct);
        return ChecklistSecuriteMapper.VersDto(creee!);
    }

    public async Task<ChecklistSecuriteDto> DeciderPointAsync(Guid projetId, Guid checklistId, Guid pointId, DeciderPointControleDto dto, CancellationToken ct = default)
    {
        await validateurPoint.ValidateAndThrowAsync(dto, ct);
        ChecklistSecurite? checklist = null;
        await acces.EcrireAsync(projetId, async (projet, p, c) =>
        {
            checklist = await checklists.ObtenirAsync(projetId, checklistId, c) ?? throw new IntrouvableException("Checklist introuvable.");
            await service.DeciderPointAsync(projet, checklist, pointId, ChecklistSecuriteMapper.VersEntite(dto.Statut), dto.Commentaire, p.AgentId, horloge.Aujourdhui, horloge.Maintenant, c);
        }, ct, verrou: true);
        return ChecklistSecuriteMapper.VersDto(checklist!);
    }
}
