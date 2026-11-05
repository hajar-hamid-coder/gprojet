using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Organisation;

namespace Gprojet.Backend.Repositories.Organisation;

/// <summary>Repository de l'agrégat Agent (agent, rattachements, compétences).</summary>
public interface IAgentRepository
{
    /// <summary>Agent suivi par le contexte, avec son entité et ses compétences ; null si absent.</summary>
    Task<Agent?> ObtenirAsync(Guid id, CancellationToken ct = default);

    /// <summary>Agents du périmètre (et l'agent courant) correspondant aux critères, triés par nom, prénom puis id.</summary>
    Task<PageResultat<Agent>> RechercherAsync(Perimetre perimetre, RechercheAgents criteres, PageRequete page, CancellationToken ct = default);

    /// <summary>Agent actif (non supprimé) portant ce matricule, sans suivi ; null sinon.</summary>
    Task<Agent?> ObtenirActifParMatriculeAsync(string matricule, CancellationToken ct = default);

    /// <summary>Agent actif portant ce courriel (insensible à la casse), sans suivi ; null sinon.</summary>
    Task<Agent?> ObtenirActifParEmailAsync(string email, CancellationToken ct = default);

    Task<bool> MatriculeExisteAsync(string matricule, CancellationToken ct = default);

    /// <summary>Insensible à la casse (index <c>ux_agent_email</c> sur lower(email)) ; <paramref name="sauf"/> exclut l'agent en cours de modification.</summary>
    Task<bool> EmailExisteAsync(string email, Guid? sauf, CancellationToken ct = default);

    Task<Fonction?> ObtenirFonctionAsync(Guid fonctionId, CancellationToken ct = default);

    /// <summary>Rattachement ouvert (sans date de fin) suivi par le contexte, ce qui l'ajoute à <c>Agent.Rattachements</c> ; null s'il n'y en a pas.</summary>
    Task<Rattachement?> ObtenirRattachementOuvertAsync(Guid agentId, CancellationToken ct = default);

    /// <summary>Historique des rattachements, du plus récent au plus ancien.</summary>
    Task<IReadOnlyList<Rattachement>> ListerRattachementsAsync(Guid agentId, CancellationToken ct = default);

    void Ajouter(Agent agent);

    void Ajouter(Rattachement rattachement);

    void Ajouter(AgentCompetence competence);

    void Supprimer(AgentCompetence competence);

    /// <summary>Fixe le jeton de concurrence (xmin) lu par le client : le prochain enregistrement échoue si la ligne a changé.</summary>
    void AppliquerVersionAttendue(Agent agent, uint version);
}
