using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Organisation;
using Gprojet.Backend.Repositories.Organisation;

namespace Gprojet.Backend.Tests.Unitaires.Organisation;

/// <summary>Repository d'agents en mémoire : seuls les rattachements et les unicités servent aux tests de service.</summary>
public sealed class DepotAgentsFactice : IAgentRepository
{
    public List<Agent> Agents { get; } = [];

    public List<Rattachement> Rattachements { get; } = [];

    public Task<Agent?> ObtenirAsync(Guid id, CancellationToken ct = default) => Task.FromResult(Agents.FirstOrDefault(a => a.Id == id));

    public Task<PageResultat<Agent>> RechercherAsync(Perimetre perimetre, RechercheAgents criteres, PageRequete page, CancellationToken ct = default) =>
        throw new NotSupportedException();

    public Task<Agent?> ObtenirActifParMatriculeAsync(string matricule, CancellationToken ct = default) =>
        Task.FromResult(Agents.FirstOrDefault(a => a.Matricule == matricule && a.Actif));

    public Task<Agent?> ObtenirActifParEmailAsync(string email, CancellationToken ct = default) =>
        Task.FromResult(Agents.FirstOrDefault(a => string.Equals(a.Email, email, StringComparison.OrdinalIgnoreCase) && a.Actif));

    public Task<bool> MatriculeExisteAsync(string matricule, CancellationToken ct = default) => Task.FromResult(Agents.Any(a => a.Matricule == matricule));

    public Task<bool> EmailExisteAsync(string email, Guid? sauf, CancellationToken ct = default) =>
        Task.FromResult(Agents.Any(a => a.Id != sauf && string.Equals(a.Email, email, StringComparison.OrdinalIgnoreCase)));

    public Task<Fonction?> ObtenirFonctionAsync(Guid fonctionId, CancellationToken ct = default) => Task.FromResult<Fonction?>(null);

    public Task<Rattachement?> ObtenirRattachementOuvertAsync(Guid agentId, CancellationToken ct = default) =>
        Task.FromResult(Rattachements.FirstOrDefault(r => r.AgentId == agentId && r.DateFin is null));

    public Task<IReadOnlyList<Rattachement>> ListerRattachementsAsync(Guid agentId, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<Rattachement>>([.. Rattachements.Where(r => r.AgentId == agentId)]);

    public void Ajouter(Agent agent) => Agents.Add(agent);

    public void Ajouter(Rattachement rattachement) => Rattachements.Add(rattachement);

    public void Ajouter(AgentCompetence competence)
    {
    }

    public void Supprimer(AgentCompetence competence)
    {
    }

    public void AppliquerVersionAttendue(Agent agent, uint version)
    {
    }
}
