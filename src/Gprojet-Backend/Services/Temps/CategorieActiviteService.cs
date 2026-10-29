using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Temps;
using Gprojet.Backend.Repositories.Temps;

namespace Gprojet.Backend.Services.Temps;

public sealed class CategorieActiviteService(ICategorieActiviteRepository categories) : ICategorieActiviteService
{
    public async Task<CategorieActivite> CreerAsync(string code, string libelle, bool estProjet, CancellationToken ct = default)
    {
        if (await categories.CodeExisteAsync(code, ct))
        {
            throw new ConflitException("Ce code de catégorie d'activité est déjà utilisé.");
        }

        var categorie = new CategorieActivite { Code = code, Libelle = libelle, EstProjet = estProjet };
        categories.Ajouter(categorie);
        return categorie;
    }
}
