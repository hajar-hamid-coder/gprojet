using Gprojet.Backend.Entities.Temps;

namespace Gprojet.Backend.Services.Temps;

/// <summary>Règles du référentiel des catégories d'activité (pas de commit : le cas d'usage le gère).</summary>
public interface ICategorieActiviteService
{
    /// <summary>Code unique (409 sinon).</summary>
    Task<CategorieActivite> CreerAsync(string code, string libelle, bool estProjet, CancellationToken ct = default);
}
