using Gprojet.Backend.Common;
using Gprojet.Backend.Common.Gitlab;
using Gprojet.Backend.Entities.Planification;
using Gprojet.Backend.Entities.Projets;
using Gprojet.Backend.Repositories.Projets;
using Gprojet.Backend.Services.Planification;
using Gprojet.Backend.Services.Projets;

namespace Gprojet.Backend.Services.Gitlab;

public sealed class TicketGitlabService(IClientGitlab gitlab, IDepotGitlabRepository depots, ISuiviProjetService suivi) : ITicketGitlabService
{
    private const string Base = "main";
    private const int BranchesMax = 5;
    private const int CommitsMax = 20;

    public async Task<CodeTicket> ConsulterAsync(Projet projet, Ticket ticket, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        var suggeree = NomBrancheTicket.Generer(ticket.Numero, ticket.Titre);
        if (!gitlab.EstConfigure)
        {
            return new CodeTicket(EtatCode.NonConfigure, suggeree, false, [], [], []);
        }

        if (await DepotCibleAsync(projet.Id, ct) is not { } depot)
        {
            return new CodeTicket(EtatCode.SansDepot, suggeree, false, [], [], []);
        }

        var branches = new List<BrancheTicket>();
        var commits = new List<GitlabCommit>();
        var merges = new List<GitlabMergeRequestResume>();
        foreach (var b in (await gitlab.ListerBranchesAsync(depot.DepotGitlabId, NomBrancheTicket.Prefixe(ticket.Numero), ct)).Take(BranchesMax))
        {
            var pipeline = await gitlab.DernierPipelineAsync(depot.DepotGitlabId, b.Name, ct);
            branches.Add(new BrancheTicket(b.Name, b.WebUrl, pipeline?.Status, pipeline?.WebUrl));
            commits.AddRange(await gitlab.ListerCommitsDeBrancheAsync(depot.DepotGitlabId, b.Name, Base, ct));
            merges.AddRange(await gitlab.ListerMergeRequestsDeBrancheAsync(depot.DepotGitlabId, b.Name, ct));
        }

        return new CodeTicket(EtatCode.Disponible, suggeree, await suivi.PeutEcrireAsync(projet, acteurId, jour, ct), branches,
            [.. commits.DistinctBy(c => c.Id).Take(CommitsMax)], [.. merges.DistinctBy(m => m.Iid)]);
    }

    public async Task<BrancheTicket> CreerBrancheAsync(Projet projet, Ticket ticket, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureTachesAsync(projet, acteurId, jour, ct);
        if (!gitlab.EstConfigure)
        {
            throw new RegleMetierException("GitLab n'est pas configuré.");
        }

        var depot = await DepotCibleAsync(projet.Id, ct) ?? throw new RegleMetierException("Aucun dépôt GitLab n'est lié à ce projet.");
        var nom = NomBrancheTicket.Generer(ticket.Numero, ticket.Titre);
        if ((await gitlab.ListerBranchesAsync(depot.DepotGitlabId, nom, ct)).Any(b => b.Name == nom))
        {
            throw new ConflitException($"La branche {nom} existe déjà.");
        }

        await gitlab.CreerBrancheAsync(depot.DepotGitlabId, nom, Base, ct);
        return new BrancheTicket(nom, $"{depot.UrlWeb.TrimEnd('/')}/-/tree/{nom}", null, null);
    }

    private async Task<DepotGitlab?> DepotCibleAsync(Guid projetId, CancellationToken ct) =>
        (await depots.ListerAsync(projetId, ct)).OrderBy(d => d.TypeDepot).FirstOrDefault();
}
