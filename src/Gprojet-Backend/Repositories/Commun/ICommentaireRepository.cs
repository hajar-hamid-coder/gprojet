using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Commun;

namespace Gprojet.Backend.Repositories.Commun;

/// <summary>Repository de l'agrégat Commentaire (table commun.commentaire).</summary>
public interface ICommentaireRepository
{
    /// <summary>Projet de l'élément commenté s'il existe et relève du périmètre ; null sinon (absent et hors périmètre sont indiscernables).</summary>
    Task<Guid?> ProjetIdDeLaCibleAsync(TypeCibleCommentaire type, Guid cibleId, Perimetre perimetre, CancellationToken ct = default);

    /// <summary>Commentaires de l'élément avec leur auteur (suivis), par date de création puis id.</summary>
    Task<IReadOnlyList<Commentaire>> ListerAsync(TypeCibleCommentaire type, Guid cibleId, CancellationToken ct = default);

    Task<Commentaire?> ObtenirAsync(Guid id, CancellationToken ct = default);

    void Ajouter(Commentaire commentaire);

    void Supprimer(Commentaire commentaire);
}
