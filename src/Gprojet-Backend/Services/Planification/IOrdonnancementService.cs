using Gprojet.Backend.Entities.Planification;
using Gprojet.Backend.Entities.Projets;

namespace Gprojet.Backend.Services.Planification;

/// <summary>
/// Dépendances entre tâches et contrôle de démarrage (H-097). Aucun enregistrement ici. Écriture : mêmes droits que les tâches
/// (403, 422 si projet clos). Les deux tâches d'une dépendance appartiennent au projet (contrôlé par le cas d'usage).
/// </summary>
public interface IOrdonnancementService
{
    /// <summary>Auto-dépendance : 400 ; paire déjà liée : 409 ; cycle dans le graphe du projet : 422.</summary>
    Task AjouterDependanceAsync(Projet projet, DependanceTache saisie, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    /// <summary>Applique prédécesseur, successeur, type et délai de <paramref name="saisie"/> ; mêmes contrôles que l'ajout.</summary>
    Task ModifierDependanceAsync(Projet projet, DependanceTache existante, DependanceTache saisie, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    Task SupprimerDependanceAsync(Projet projet, DependanceTache dependance, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    /// <summary>
    /// Passe la tâche (catégorie A_FAIRE) au premier statut EN_COURS atteignable de son workflow (transition permise à l'acteur, 422 sinon).
    /// Un prédécesseur FD non terminé ou DD non démarré bloque : mode BLOQUANT → 422 ; mode SOUPLE → justification obligatoire (400),
    /// puis une dérogation par prédécesseur non prêt. FF et DF contraignent la fin du successeur : sans effet au démarrage.
    /// </summary>
    Task DemarrerAsync(Projet projet, Tache tache, string? justification, Guid acteurId, DateTimeOffset maintenant, CancellationToken ct = default);

    /// <summary>
    /// Termine la tâche : tant qu'un ticket bloquant (marqué bloquant, statut non TERMINE) est ouvert → 409 avec la liste ; sinon passe au premier statut
    /// TERMINE atteignable de son workflow (transition permise à l'acteur, 422 sinon), pose la date de fin réelle (jour métier de <paramref name="maintenant"/>).
    /// </summary>
    Task TerminerAsync(Projet projet, Tache tache, Guid acteurId, DateTimeOffset maintenant, CancellationToken ct = default);
}
