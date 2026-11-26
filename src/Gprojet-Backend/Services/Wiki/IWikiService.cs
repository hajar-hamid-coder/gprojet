using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Projets;
using Gprojet.Backend.Entities.Wiki;

namespace Gprojet.Backend.Services.Wiki;

/// <summary>
/// Wiki d'un projet : pages Markdown en arborescence, une version figée à chaque changement de titre ou de contenu, restauration (qui crée une nouvelle version,
/// l'historique n'est jamais réécrit), liens vers les tickets. Écriture : droit d'écriture du projet (403, 422 si clos) ;
/// parent d'un autre projet : 404 ; parent qui ferait une boucle : 422 ; suppression d'une page qui a des sous-pages : 409.
/// </summary>
public interface IWikiService
{
    /// <summary>Ajoute <paramref name="saisie"/> (entité porteuse) comme page du projet, avec sa version 1 ; un contenu vide prend celui du modèle de code <paramref name="modeleCode"/> (inconnu : 404).</summary>
    Task CreerAsync(Projet projet, PageWiki saisie, string? commentaire, string? modeleCode, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    /// <summary>Applique parent, ordre, titre et contenu de <paramref name="saisie"/> à <paramref name="existante"/> ; une nouvelle version n'est figée que si titre ou contenu changent.</summary>
    Task ModifierAsync(Projet projet, PageWiki existante, PageWiki saisie, string? commentaire, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    /// <summary>Remet titre et contenu de la version <paramref name="numero"/> (404 si absente) et fige le résultat comme nouvelle version.</summary>
    Task RestaurerAsync(Projet projet, PageWiki page, int numero, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    Task SupprimerAsync(Projet projet, PageWiki page, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    /// <summary>Un lien par <c>[[ticket:NUMERO]]</c> distinct du contenu ; le titre n'est donné que si le ticket est dans le périmètre.</summary>
    Task<IReadOnlyList<LienWiki>> ResoudreLiensAsync(string contenu, Perimetre perimetre, CancellationToken ct = default);
}
