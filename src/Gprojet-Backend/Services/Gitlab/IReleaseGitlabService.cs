using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Planification;
using Gprojet.Backend.Entities.Projets;

namespace Gprojet.Backend.Services.Gitlab;

/// <summary>
/// Tags, releases et milestones dans le dépôt lié au projet (Backend, à défaut Frontend puis Infra). Une phase = un milestone, retrouvé par son titre (aucune persistance).
/// GitLab non configuré ou sans dépôt : 422 ; nom de tag invalide : 400 ; écriture : droit d'écriture sur le projet (403 observateur).
/// </summary>
public interface IReleaseGitlabService
{
    /// <summary>Tickets du projet, dans le périmètre, cités par les commits et merge requests fusionnées entre les deux tags.</summary>
    Task<NotesVersion> NotesAsync(Projet projet, string tag, string precedent, Perimetre perimetre, CancellationToken ct = default);

    /// <summary>Crée le tag s'il manque, génère les notes depuis <paramref name="precedent"/> et crée la release (liée au milestone de la phase si fournie).</summary>
    Task<ReleasePubliee> PublierAsync(Projet projet, Phase? phase, string tag, string precedent, string reference, string? titre, Guid acteurId, DateOnly jour, Perimetre perimetre, CancellationToken ct = default);

    /// <summary>Milestone de la phase : le crée s'il n'existe pas (idempotent).</summary>
    Task<MilestonePhase> MilestoneDePhaseAsync(Projet projet, Phase phase, Guid acteurId, DateOnly jour, CancellationToken ct = default);
}
