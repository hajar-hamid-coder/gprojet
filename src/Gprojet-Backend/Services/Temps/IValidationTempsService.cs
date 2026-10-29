using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Temps;

namespace Gprojet.Backend.Services.Temps;

/// <summary>
/// Circuit de validation des feuilles de temps (H-118), sans commit : le cas d'usage tient la transaction et le verrou de la feuille.
/// Valideur habilité = chef de l'entité de rattachement de l'agent pendant la semaine (ou d'une entité au-dessus) ou délégataire actif
/// portant le droit de validation (<see cref="Organisation.DroitDelegable.Valider"/>), jamais l'agent lui-même.
/// </summary>
public interface IValidationTempsService
{
    /// <summary>BROUILLON ou REJETEE non vide → SOUMISE ; fige le valideur attendu. 422 si vide, déjà soumise ou sans chef.</summary>
    Task SoumettreAsync(FeuilleTemps? feuille, DateTimeOffset maintenant, CancellationToken ct = default);

    /// <summary>403 pour sa propre feuille ; 404 (sans fuite d'existence) si l'acteur n'est pas habilité sur la semaine de la feuille.</summary>
    Task ExigerValideurAsync(FeuilleTemps feuille, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    /// <summary>SOUMISE → VALIDEE ou REJETEE (motif obligatoire) après <see cref="ExigerValideurAsync"/> ; 409 si la feuille n'est plus soumise.</summary>
    Task DeciderAsync(FeuilleTemps feuille, bool valider, string? motif, Guid acteurId, DateTimeOffset maintenant, DateOnly jour, CancellationToken ct = default);

    /// <summary>Chemins des entités où l'acteur valide (entité dirigée et délégations portant la validation) ; vide sinon.</summary>
    Task<IReadOnlyList<string>> CheminsDeValidationAsync(Guid acteurId, DateOnly jour, CancellationToken ct = default);

    /// <summary>Comme <see cref="CheminsDeValidationAsync"/>, limité aux divisions et directions (verrouillage, consolidation) ; 403 si vide.</summary>
    Task<IReadOnlyList<string>> CheminsDePilotageAsync(Guid acteurId, DateOnly jour, CancellationToken ct = default);

    /// <summary>VALIDEE → VERROUILLEE (irréversible par l'API).</summary>
    void Verrouiller(FeuilleTemps feuille);
}
