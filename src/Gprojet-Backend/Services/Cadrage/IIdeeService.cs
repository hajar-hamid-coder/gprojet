using Gprojet.Backend.Entities.Cadrage;
using Gprojet.Backend.Entities.Projets;

namespace Gprojet.Backend.Services.Cadrage;

/// <summary>Fiches d'idées. Écriture : mêmes habilitations que le suivi du projet (403 observateur, 422 projet clos). Idée convertie : plus modifiable (409).</summary>
public interface IIdeeService
{
    /// <summary>Doit être appelé dans la transaction du cas d'usage (numéro IDE-nnn attribué sous verrou).</summary>
    Task CreerAsync(Projet projet, Idee saisie, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    Task ModifierAsync(Projet projet, Idee existante, Idee saisie, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    /// <summary>Critères de priorisation (reach, impact, confiance, valeur, effort de <paramref name="scoring"/>) : écriture du suivi (403), idée convertie (409).</summary>
    Task NoterAsync(Projet projet, Idee idee, Idee scoring, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    Task SupprimerAsync(Projet projet, Idee idee, Guid acteurId, DateOnly jour, CancellationToken ct = default);
}
