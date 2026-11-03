using Gprojet.Backend.Entities.Modelisation;
using Gprojet.Backend.Entities.Projets;

namespace Gprojet.Backend.Services.Modelisation;

/// <summary>
/// Circuit de validation d'un modèle : BROUILLON → EN_VALIDATION → VALIDE → FIGE ; retour en BROUILLON (motif obligatoire) depuis EN_VALIDATION
/// (refus) ou VALIDE (réouverture). Soumettre : droit d'écriture du suivi (403) ; décider : chef de projet ou membre de fonction ARCHITECTE (403) ;
/// soumettre et valider exigent un contrôle de cohérence sans ERREUR (422) ; FIGE est définitif (422). Aucun enregistrement ici.
/// </summary>
public interface IModeleValidationService
{
    /// <summary>Applique la transition vers <paramref name="cible"/> et rend les valideurs du projet (destinataires d'une soumission).</summary>
    Task<IReadOnlyList<Guid>> TransitionnerAsync(ContexteEcriture c, StatutModeleDomaine cible, string? motif, CancellationToken ct = default);

    Task<EtatValidationModele> EtatAsync(Projet projet, Guid acteurId, DateOnly jour, CancellationToken ct = default);
}
