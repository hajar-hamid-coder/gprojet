using Gprojet.Backend.Entities.Commun;

namespace Gprojet.Backend.Repositories.Commun;

/// <summary>Repository de l'agrégat Paramètre (table commun.parametre).</summary>
public interface IParametreRepository
{
    Task<Parametre?> GetByCleAsync(string cle, CancellationToken ct = default);

    void Ajouter(Parametre parametre);
}
