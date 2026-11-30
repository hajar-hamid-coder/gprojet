using Gprojet.Backend.Common;

namespace Gprojet.Backend.Services.Commun;

/// <summary>Recherche globale dans le périmètre de l'appelant (projets, tâches, tickets, agents).</summary>
public interface IRechercheService
{
    /// <summary>Requête vide ou d'un seul caractère : aucun résultat. <paramref name="limite"/> est ramenée entre 1 et <see cref="RechercheService.LimiteMax"/>.</summary>
    /// <exception cref="RequeteInvalideException">Requête de plus de 100 caractères.</exception>
    Task<IReadOnlyList<ResultatRecherche>> RechercherAsync(Perimetre perimetre, string? requete, int limite, CancellationToken ct = default);
}
