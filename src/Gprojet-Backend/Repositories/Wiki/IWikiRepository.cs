using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Wiki;

namespace Gprojet.Backend.Repositories.Wiki;

/// <summary>Pages et versions du wiki d'un projet. L'appelant a déjà vérifié la visibilité du projet (périmètre).</summary>
public interface IWikiRepository
{
    Task<IReadOnlyList<PageWiki>> ListerPagesAsync(Guid projetId, CancellationToken ct = default);

    /// <summary>Page suivie par le contexte, ou null si elle n'appartient pas au projet.</summary>
    Task<PageWiki?> ObtenirPageAsync(Guid projetId, Guid pageId, CancellationToken ct = default);

    Task<bool> ADesEnfantsAsync(Guid pageId, CancellationToken ct = default);

    Task<IReadOnlyList<VersionPageWiki>> ListerVersionsAsync(Guid pageId, CancellationToken ct = default);

    Task<VersionPageWiki?> ObtenirVersionAsync(Guid pageId, int numero, CancellationToken ct = default);

    /// <summary>Titres des tickets de ces numéros qui sont dans le périmètre ; un ticket hors périmètre n'apparaît pas.</summary>
    Task<IReadOnlyDictionary<string, string>> TitresTicketsVisiblesAsync(IReadOnlyCollection<string> numeros, Perimetre perimetre, CancellationToken ct = default);

    void Ajouter(PageWiki page);

    void Ajouter(VersionPageWiki version);

    void Supprimer(PageWiki page);
}
