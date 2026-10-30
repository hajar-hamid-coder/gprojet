using Gprojet.Backend.Entities.Commun;

namespace Gprojet.Backend.Repositories.Commun;

/// <summary>Repository de l'agrégat PieceJointe (table commun.piece_jointe). Le périmètre de l'élément cible se résout par ICommentaireRepository.ProjetIdDeLaCibleAsync (mêmes cibles).</summary>
public interface IPieceJointeRepository
{
    /// <summary>Pièces non supprimées de l'élément avec leur auteur, par date de création puis id.</summary>
    Task<IReadOnlyList<PieceJointe>> ListerAsync(string typeCible, Guid cibleId, CancellationToken ct = default);

    Task<PieceJointe?> ObtenirAsync(Guid id, CancellationToken ct = default);

    void Ajouter(PieceJointe pieceJointe);

    void Supprimer(PieceJointe pieceJointe);
}
