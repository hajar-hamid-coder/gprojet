using Gprojet.Backend.Common;

namespace Gprojet.Backend.Repositories.Commun;

/// <summary>Recherche plein texte (configuration française) : lecture seule, toujours bornée par le périmètre.</summary>
public interface IRechercheRepository
{
    Task<IReadOnlyList<ResultatRecherche>> RechercherAsync(Perimetre perimetre, string requete, int limite, CancellationToken ct = default);
}
