using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Commun;

namespace Gprojet.Backend.Services.Commun;

/// <summary>
/// Pièces jointes polymorphes (mêmes cibles que les commentaires). L'élément cible doit relever du périmètre, sinon IntrouvableException (404, jamais 403).
/// Extension hors liste blanche : RequeteInvalideException (400) ; taille excessive : FichierTropGrosException (413).
/// Ne valide pas la transaction : l'orchestrateur le fait.
/// </summary>
public interface IPieceJointeService
{
    Task<IReadOnlyList<PieceJointe>> ListerAsync(TypeCibleCommentaire type, Guid cibleId, Perimetre perimetre, CancellationToken ct = default);

    Task<PieceJointe> AjouterAsync(TypeCibleCommentaire type, Guid cibleId, string nomFichier, Stream contenu, Perimetre perimetre, CancellationToken ct = default);

    Task<ContenuPieceJointe> OuvrirAsync(Guid id, Perimetre perimetre, CancellationToken ct = default);

    /// <summary>Suppression logique, réservée à l'auteur du téléversement (AccesRefuseException sinon).</summary>
    Task SupprimerAsync(Guid id, Perimetre perimetre, CancellationToken ct = default);
}
