using Gprojet.Backend.Entities.Temps;

namespace Gprojet.Backend.Repositories.Temps;

/// <summary>Repository de l'agrégat Catégorie d'activité (référentiel du temps).</summary>
public interface ICategorieActiviteRepository
{
    Task<CategorieActivite?> GetByIdAsync(Guid id, CancellationToken ct = default);

    /// <summary>Catégories triées par libellé ; <paramref name="seulementActives"/> = celles proposées à la saisie.</summary>
    Task<IReadOnlyList<CategorieActivite>> ListerAsync(bool seulementActives, CancellationToken ct = default);

    Task<CategorieActivite?> ObtenirParCodeAsync(string code, CancellationToken ct = default);

    Task<bool> CodeExisteAsync(string code, CancellationToken ct = default);

    void Ajouter(CategorieActivite categorie);

    void AppliquerVersionAttendue(CategorieActivite categorie, uint version);
}
