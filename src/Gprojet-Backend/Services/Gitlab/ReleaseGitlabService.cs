using Gprojet.Backend.Common;
using Gprojet.Backend.Common.Gitlab;
using Gprojet.Backend.Entities.Planification;
using Gprojet.Backend.Entities.Projets;
using Gprojet.Backend.Repositories.Planification;
using Gprojet.Backend.Repositories.Projets;
using Gprojet.Backend.Services.Planification;
using Gprojet.Backend.Services.Projets;

namespace Gprojet.Backend.Services.Gitlab;

public sealed class ReleaseGitlabService(IClientGitlab gitlab, IDepotGitlabRepository depots, ITicketRepository tickets, ISuiviProjetService suivi) : IReleaseGitlabService
{
    public async Task<NotesVersion> NotesAsync(Projet projet, string tag, string precedent, Perimetre perimetre, CancellationToken ct = default)
    {
        VerifierTag(tag);
        VerifierTag(precedent);
        var depot = await DepotAsync(projet.Id, ct);
        return await GenererAsync(projet, depot.DepotGitlabId, tag, precedent, perimetre, ct);
    }

    public async Task<ReleasePubliee> PublierAsync(Projet projet, Phase? phase, string tag, string precedent, string reference, string? titre, Guid acteurId, DateOnly jour, Perimetre perimetre, CancellationToken ct = default)
    {
        VerifierTag(tag);
        VerifierTag(precedent);
        if (!NomTag.EstReferenceValide(reference))
        {
            throw new RequeteInvalideException("Référence invalide.");
        }

        await suivi.ExigerEcritureTachesAsync(projet, acteurId, jour, ct);
        var depot = await DepotAsync(projet.Id, ct);
        var id = depot.DepotGitlabId;
        if (!(await gitlab.ListerTagsAsync(id, ct)).Any(t => t.Name == tag))
        {
            await gitlab.CreerTagAsync(id, tag, reference, ct);
        }

        var notes = await GenererAsync(projet, id, tag, precedent, perimetre, ct);
        var milestone = phase is null ? null : (await AssurerMilestoneAsync(id, phase, ct)).Title;
        await gitlab.CreerReleaseAsync(id, tag, string.IsNullOrWhiteSpace(titre) ? tag : titre.Trim(), notes.Markdown, milestone is null ? [] : [milestone], ct);
        return new ReleasePubliee(tag, milestone, $"{depot.UrlWeb.TrimEnd('/')}/-/releases/{Uri.EscapeDataString(tag)}", notes);
    }

    public async Task<MilestonePhase> MilestoneDePhaseAsync(Projet projet, Phase phase, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureTachesAsync(projet, acteurId, jour, ct);
        var m = await AssurerMilestoneAsync((await DepotAsync(projet.Id, ct)).DepotGitlabId, phase, ct);
        return new MilestonePhase(m.Id, m.Title);
    }

    internal static string TitreMilestone(Phase phase) => string.IsNullOrWhiteSpace(phase.Code) ? phase.Nom : $"{phase.Code} - {phase.Nom}";

    private async Task<GitlabMilestone> AssurerMilestoneAsync(long depotId, Phase phase, CancellationToken ct)
    {
        var titre = TitreMilestone(phase);
        return (await gitlab.ListerMilestonesAsync(depotId, ct)).FirstOrDefault(m => m.Title == titre)
            ?? await gitlab.CreerMilestoneAsync(depotId, titre, phase.Objectif ?? string.Empty, ct);
    }

    private async Task<NotesVersion> GenererAsync(Projet projet, long depotId, string tag, string precedent, Perimetre perimetre, CancellationToken ct)
    {
        var commits = await gitlab.ListerCommitsDeBrancheAsync(depotId, tag, precedent, ct);
        var mrs = new List<GitlabMergeRequestResume>();
        foreach (var c in commits)
        {
            mrs.AddRange(await gitlab.ListerMergeRequestsDuCommitAsync(depotId, c.Id, ct));
        }

        var trouves = new List<Ticket>();
        foreach (var numero in GenerateurNotesVersion.NumerosFusionnes(commits, mrs))
        {
            // Périmètre puis projet : un ticket d'un autre projet ou hors périmètre n'apparaît jamais.
            if (await tickets.ObtenirParNumeroAsync(numero, perimetre, ct) is { } t && t.ProjetId == projet.Id)
            {
                trouves.Add(t);
            }
        }

        return new NotesVersion(tag, precedent, GenerateurNotesVersion.Composer(tag, precedent, trouves.Select(t => (t.Numero, t.Titre))), [.. trouves.Select(t => t.Numero)]);
    }

    private static void VerifierTag(string tag)
    {
        if (!NomTag.EstValide(tag))
        {
            throw new RequeteInvalideException("Nom de tag invalide.");
        }
    }

    private async Task<DepotGitlab> DepotAsync(Guid projetId, CancellationToken ct)
    {
        if (!gitlab.EstConfigure)
        {
            throw new RegleMetierException("GitLab n'est pas configuré.");
        }

        return (await depots.ListerAsync(projetId, ct)).OrderBy(d => d.TypeDepot).FirstOrDefault()
            ?? throw new RegleMetierException("Aucun dépôt GitLab n'est lié à ce projet.");
    }
}
