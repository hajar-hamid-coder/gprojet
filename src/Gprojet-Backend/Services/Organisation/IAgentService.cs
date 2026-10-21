using Gprojet.Backend.Entities.Organisation;

namespace Gprojet.Backend.Services.Organisation;

/// <summary>Règles des agents : unicités, rattachements (un seul ouvert), mutation, compétences.</summary>
public interface IAgentService
{
    /// <summary>Crée l'agent et son premier rattachement (ouvert aujourd'hui).</summary>
    /// <exception cref="Common.RequeteInvalideException">Entité inactive ou fonction inconnue.</exception>
    /// <exception cref="Common.ConflitException">Matricule ou e-mail déjà utilisé.</exception>
    Task<Agent> CreerAsync(string matricule, string nom, string prenom, string email, string? telephone, EntiteOrganisationnelle entite, Guid? fonctionId, decimal capaciteHebdoH, CancellationToken ct = default);

    Task ModifierAsync(Agent agent, string nom, string prenom, string email, string? telephone, Guid? fonctionId, decimal capaciteHebdoH, CancellationToken ct = default);

    /// <summary>
    /// Clôt le rattachement ouvert la veille, ouvre le nouveau aujourd'hui et met à jour <c>agent.EntiteId</c>.
    /// Refusée (409) si l'agent dirige une entité ou si son rattachement actuel date d'aujourd'hui.
    /// </summary>
    Task MuterAsync(Agent agent, EntiteOrganisationnelle nouvelleEntite, string? motif, CancellationToken ct = default);

    /// <summary>Ouvre un rattachement. Suppose le rattachement ouvert de l'agent déjà chargé dans <c>Agent.Rattachements</c> ; 409 s'il en reste un d'ouvert.</summary>
    void OuvrirRattachement(Agent agent, EntiteOrganisationnelle entite, string? motif);

    /// <summary>Ajoute la compétence ou change son niveau.</summary>
    void DefinirCompetence(Agent agent, Competence competence, short niveau);

    /// <exception cref="Common.IntrouvableException">L'agent n'a pas cette compétence.</exception>
    void RetirerCompetence(Agent agent, Guid competenceId);
}
