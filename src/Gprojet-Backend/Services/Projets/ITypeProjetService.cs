using Gprojet.Backend.Entities.Projets;

namespace Gprojet.Backend.Services.Projets;

/// <summary>Règles du référentiel des types de projet et de leurs modèles de phases (pas de commit : le cas d'usage le gère).</summary>
public interface ITypeProjetService
{
    /// <summary>Code unique (409 sinon).</summary>
    Task<TypeProjet> CreerAsync(string code, string libelle, string? description, CancellationToken ct = default);

    /// <summary>Suppression logique du type et de ses modèles ; 409 si au moins un projet non supprimé l'utilise.</summary>
    Task SupprimerAsync(TypeProjet type, CancellationToken ct = default);

    /// <summary>Ajoute le modèle en dernière position.</summary>
    Task<ModelePhase> AjouterModeleAsync(TypeProjet type, ModelePhase modele, CancellationToken ct = default);

    /// <summary>Retire le modèle ; renvoie les modèles restants (à renuméroter 1..n).</summary>
    Task<IReadOnlyList<ModelePhase>> SupprimerModeleAsync(ModelePhase modele, CancellationToken ct = default);

    /// <summary>
    /// Les modèles dans l'ordre demandé ; la liste doit contenir exactement les modèles du type, une fois chacun
    /// (sinon <c>RequeteInvalideException</c>).
    /// </summary>
    Task<IReadOnlyList<ModelePhase>> OrdonnerAsync(Guid typeId, IReadOnlyList<Guid> ids, CancellationToken ct = default);
}
