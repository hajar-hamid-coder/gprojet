using Gprojet.Backend.Entities.Projets;

namespace Gprojet.Backend.Services.Projets;

/// <summary>
/// Équipe d'un projet (H-077). Le projet doit avoir été verrouillé et chargé avec ses membres ; aucun enregistrement ici.
/// Acteur : chef du service porteur ou délégataire du droit d'affecter (403 sinon). Projet sans service porteur ou non
/// EN_COURS, agent non admissible, chef de projet non membre : 422 ; déjà membre : 409 ; membre absent : 404.
/// Membre / chef de projet = agent actif du service porteur ; observateur = tout agent actif.
/// </summary>
public interface IEquipeProjetService
{
    /// <summary>Même règle que la gestion, sans lever d'exception : sert aux indicateurs de la fiche projet.</summary>
    Task<bool> PeutGererAsync(Projet projet, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    Task<ResultatEquipe> AjouterAsync(Projet projet, Guid agentId, MembreProjet saisie, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    /// <summary>Applique quota et dates ; <paramref name="role"/> vide = rôle inchangé (refusé s'il vise le chef de projet).</summary>
    Task<ResultatEquipe> ModifierAsync(Projet projet, Guid membreId, RoleProjet? role, decimal quotaPct, DateOnly? debut, DateOnly? fin, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    /// <summary>Retire le membre (suppression logique) ; s'il était chef de projet, le projet n'en a plus.</summary>
    Task<MembreProjet> RetirerAsync(Projet projet, Guid membreId, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    /// <summary>Le membre désigné passe CHEF_PROJET, l'ancien chef redevient MEMBRE.</summary>
    Task<ResultatEquipe> DesignerChefAsync(Projet projet, Guid agentId, Guid acteurId, DateOnly jour, CancellationToken ct = default);
}
