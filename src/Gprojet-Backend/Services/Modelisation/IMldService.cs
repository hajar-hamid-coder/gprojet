using Gprojet.Backend.Entities.Modelisation;

namespace Gprojet.Backend.Services.Modelisation;

/// <summary>MLD dérivé d'un modèle (tables <c>table_bd</c>, <c>colonne</c>, <c>cle_etrangere</c>).</summary>
public interface IMldService
{
    /// <summary>
    /// (Re)génère le MLD persisté depuis le modèle complet (<see cref="TransformationMcdMld"/>). Droit d'écriture du modèle (403 / 422) ; refusée sans rien écrire
    /// si le contrôle de cohérence relève une ERREUR. Régénération idempotente : chaque élément est apparié par sa source (puis par son nom), mis à jour
    /// seulement s'il diffère ; ce qui n'a plus de source est supprimé logiquement ; un élément <c>est_surchargee</c> est conservé tel quel et chaque écart
    /// avec la valeur recalculée est rendu comme conflit.
    /// </summary>
    Task<ResultatGenerationMld> GenererAsync(ContexteEcriture c, ModeleDomaine complet, CancellationToken ct = default);
}
