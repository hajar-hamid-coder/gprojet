using Gprojet.Backend.Entities.Modelisation;

namespace Gprojet.Backend.Services.Modelisation;

/// <summary>MPD d'un modèle : script DDL PostgreSQL de son MLD.</summary>
public interface IMpdService
{
    /// <summary>
    /// Script DDL du MLD persisté (état après surcharges : noms, types, nullabilité, défauts, FK) complété des contraintes UNIQUE / CHECK
    /// recalculées par <see cref="TransformationMcdMld"/> (non persistées), colonnes ramenées à leur nom persisté. Refusé (défauts) si le contrôle
    /// de cohérence relève une ERREUR ; <see cref="Common.RegleMetierException"/> (422) si le MLD n'a jamais été généré.
    /// </summary>
    Task<ResultatGenerationMpd> GenererSqlAsync(ModeleDomaine complet, CancellationToken ct = default);
}
