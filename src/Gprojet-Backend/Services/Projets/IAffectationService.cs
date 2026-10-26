using Gprojet.Backend.Entities.Projets;

namespace Gprojet.Backend.Services.Projets;

/// <summary>
/// Affectation en cascade d'un projet (H-073). Entité détentrice = porteuse, sinon créatrice. Le projet doit avoir été
/// verrouillé et chargé avec toutes ses affectations ; aucun enregistrement ici (voir <see cref="TransitionAffectation"/>).
/// Acteur : chef de l'entité concernée ou délégataire portant le droit d'affecter sur elle (403 sinon).
/// Refus : affectation absente 404, état déjà changé 409, cible ou statut de projet invalide 422, motif manquant 400.
/// </summary>
public interface IAffectationService
{
    /// <summary>
    /// L'entité détentrice confie le projet (EN_AFFECTATION) à une sous-entité directe active (division ou service) décrite par
    /// <paramref name="saisie"/> (cible, instructions, échéance, charge). Refus s'il y a déjà une affectation en attente (409).
    /// </summary>
    Task<TransitionAffectation> AffecterAsync(Projet projet, AffectationProjet saisie, Guid acteurId, DateTimeOffset maintenant, DateOnly jour, CancellationToken ct = default);

    /// <summary>La cible prend le projet : entité porteuse et chemin = la cible ; EN_COURS si c'est un service.</summary>
    Task<TransitionAffectation> AccepterAsync(Projet projet, Guid affectationId, Guid acteurId, DateTimeOffset maintenant, DateOnly jour, CancellationToken ct = default);

    /// <summary>La cible refuse avec un motif : le projet revient à l'entité source.</summary>
    Task<TransitionAffectation> RenvoyerAsync(Projet projet, Guid affectationId, string motif, Guid acteurId, DateTimeOffset maintenant, DateOnly jour, CancellationToken ct = default);

    /// <summary>L'émetteur retire une affectation encore en attente : le projet revient à l'entité source.</summary>
    Task<TransitionAffectation> AnnulerAsync(Projet projet, Guid affectationId, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    /// <summary>
    /// L'émetteur retire l'affectation active (en attente ou acceptée sans affectation plus bas) avec un motif et confie le
    /// projet à une autre sous-entité directe de la même source (<paramref name="saisie"/>).
    /// </summary>
    Task<TransitionAffectation> ReaffecterAsync(Projet projet, Guid affectationId, AffectationProjet saisie, string motif, Guid acteurId, DateTimeOffset maintenant, DateOnly jour, CancellationToken ct = default);
}
