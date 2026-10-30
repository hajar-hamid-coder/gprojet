using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Commun;

namespace Gprojet.Backend.Services.Commun;

/// <summary>
/// Commentaires polymorphes. L'élément commenté doit relever du périmètre (sinon IntrouvableException, 404, jamais 403) ;
/// seul l'auteur modifie ou supprime son commentaire (AccesRefuseException). Ne valide pas la transaction : l'orchestrateur le fait.
/// </summary>
public interface ICommentaireService
{
    /// <summary>Fil de l'élément dans l'ordre de lecture (chaque réponse suit son parent ; frères par date).</summary>
    Task<IReadOnlyList<LigneFil>> ListerAsync(TypeCibleCommentaire type, Guid cibleId, Perimetre perimetre, CancellationToken ct = default);

    Task<ResultatCommentaire> AjouterAsync(TypeCibleCommentaire type, Guid cibleId, Guid? parentId, string contenu, Perimetre perimetre, CancellationToken ct = default);

    Task<ResultatCommentaire> ModifierAsync(Guid id, string contenu, Perimetre perimetre, CancellationToken ct = default);

    Task SupprimerAsync(Guid id, Perimetre perimetre, CancellationToken ct = default);
}
