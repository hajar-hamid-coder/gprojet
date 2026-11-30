using Gprojet.Backend.Common;
using Gprojet.Backend.Repositories.Commun;

namespace Gprojet.Backend.Services.Commun;

public sealed class RechercheService(IRechercheRepository repository) : IRechercheService
{
    public const int LimiteMax = 20;
    private const int LongueurMax = 100;

    public async Task<IReadOnlyList<ResultatRecherche>> RechercherAsync(Perimetre perimetre, string? requete, int limite, CancellationToken ct = default)
    {
        var texte = requete?.Trim() ?? "";
        if (texte.Length < 2)
        {
            return [];
        }

        if (texte.Length > LongueurMax)
        {
            throw new RequeteInvalideException($"La recherche ne peut pas dépasser {LongueurMax} caractères.");
        }

        return await repository.RechercherAsync(perimetre, texte, Math.Clamp(limite, 1, LimiteMax), ct);
    }
}
