using Gprojet.Backend.Entities.Exigences;
using Gprojet.Backend.Entities.Projets;

namespace Gprojet.Backend.Services.Exigences;

/// <summary>
/// User stories et critères d'acceptation. Droit : écriture (403 / 422). L'exigence liée doit être une exigence courante du même projet (422).
/// Un critère est borné à <see cref="MaxCriteres"/> par story (422).
/// </summary>
public interface IUserStoryService
{
    const int MaxCriteres = 50;

    Task AjouterAsync(Projet projet, UserStory saisie, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    Task ModifierAsync(Projet projet, UserStory existante, UserStory saisie, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    Task SupprimerAsync(Projet projet, UserStory story, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    /// <summary>Ajoute un critère à la fin de la liste.</summary>
    Task AjouterCritereAsync(Projet projet, UserStory story, CritereAcceptation saisie, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    Task ModifierCritereAsync(Projet projet, CritereAcceptation existant, CritereAcceptation saisie, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    Task SupprimerCritereAsync(Projet projet, CritereAcceptation critere, Guid acteurId, DateOnly jour, CancellationToken ct = default);
}
