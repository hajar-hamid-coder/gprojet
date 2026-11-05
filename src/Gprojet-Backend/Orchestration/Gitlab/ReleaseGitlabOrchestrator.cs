using Gprojet.Backend.Common;
using Gprojet.Backend.Contracts.Gitlab;
using Gprojet.Backend.Entities.Projets;
using Gprojet.Backend.Mapping.Gitlab;
using Gprojet.Backend.Repositories.Planification;
using Gprojet.Backend.Repositories.Projets;
using Gprojet.Backend.Services.Gitlab;

namespace Gprojet.Backend.Orchestration.Gitlab;

/// <summary>Releases, notes de version et milestones de phase. Projet ou phase hors périmètre : 404 ; publication : droit d'écriture (403 observateur).</summary>
public sealed class ReleaseGitlabOrchestrator(
    IReleaseGitlabService service,
    IProjetRepository projets,
    IPhaseRepository phases,
    IPerimetreCourant perimetre,
    ICurrentUser utilisateur,
    IHorloge horloge)
{
    public async Task<NotesVersionDto> NotesAsync(Guid projetId, string tag, string precedent, CancellationToken ct = default)
    {
        var p = await perimetre.ObtenirAsync(ct);
        return ReleaseMapper.VersDto(await service.NotesAsync(await ProjetAsync(projetId, p, ct), tag, precedent, p, ct));
    }

    public async Task<ReleaseGitlabDto> PublierAsync(Guid projetId, CreerReleaseDto dto, CancellationToken ct = default)
    {
        var p = await perimetre.ObtenirAsync(ct);
        var projet = await ProjetAsync(projetId, p, ct);
        var phase = dto.PhaseId is { } id ? await phases.ObtenirAsync(projetId, id, ct) ?? throw new IntrouvableException("Phase introuvable.") : null;
        return ReleaseMapper.VersDto(await service.PublierAsync(projet, phase, dto.Tag, dto.TagPrecedent, dto.Reference ?? "main", dto.Titre, utilisateur.Id, horloge.Aujourdhui, p, ct));
    }

    public async Task<MilestonePhaseDto> MilestoneAsync(Guid projetId, Guid phaseId, CancellationToken ct = default)
    {
        var projet = await ProjetAsync(projetId, await perimetre.ObtenirAsync(ct), ct);
        var phase = await phases.ObtenirAsync(projetId, phaseId, ct) ?? throw new IntrouvableException("Phase introuvable.");
        return ReleaseMapper.VersDto(await service.MilestoneDePhaseAsync(projet, phase, utilisateur.Id, horloge.Aujourdhui, ct));
    }

    private async Task<Projet> ProjetAsync(Guid projetId, Perimetre p, CancellationToken ct) =>
        await projets.ObtenirPourSuiviAsync(projetId, p, ct) ?? throw new IntrouvableException("Projet introuvable.");
}
