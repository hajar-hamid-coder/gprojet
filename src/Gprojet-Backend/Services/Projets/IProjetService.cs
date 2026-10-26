using Gprojet.Backend.Entities.Projets;

namespace Gprojet.Backend.Services.Projets;

/// <summary>Règles du cycle de vie d'un projet (pas de commit : le cas d'usage le gère, dans une transaction).</summary>
public interface IProjetService
{
    /// <summary>
    /// Crée le projet décrit par <paramref name="saisie"/> (champs libres, type, priorité, dates) au nom d'une entité où
    /// <paramref name="createurId"/> peut créer : celle qu'il dirige ou qui lui est déléguée avec le droit (403 sinon ;
    /// <paramref name="entiteId"/> obligatoire, 400, s'il en a plusieurs). Code PREFIXE-AAAA-NNNN, phases copiées des modèles
    /// du type (422 si le type est inactif), statut EN_COURS porté par l'entité si c'est un service, EN_AFFECTATION sinon.
    /// Doit être appelée dans une transaction (verrou du générateur de code).
    /// </summary>
    Task<Projet> CreerAsync(Projet saisie, Guid createurId, Guid? entiteId, DateOnly jour, CancellationToken ct = default);
}
