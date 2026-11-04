using Gprojet.Backend.Services.Modelisation;

namespace Gprojet.Backend.Services.Generation;

/// <summary>Personnalisation des templates d'un projet : surcharge propre à sa configuration d'un template embarqué, par son nom.</summary>
public interface ITemplateGenerationService
{
    /// <summary>Templates effectifs (embarqués, globaux et surcharges du projet) triés par nom.</summary>
    Task<IReadOnlyList<TemplateEffectif>> ListerAsync(Guid projetId, CancellationToken ct = default);

    Task<TemplateEffectif?> ObtenirAsync(Guid projetId, string nom, CancellationToken ct = default);

    /// <summary>
    /// Droit du suivi du projet (403 / 422), nom d'un template embarqué (404 sinon), rendu d'essai dans le bac à sable sur le modèle d'exemple
    /// (erreurs rapportées avec ligne et colonne, rien n'est enregistré), puis création de la surcharge (et de la configuration par défaut si besoin)
    /// ou modification de la surcharge existante (<paramref name="versionAttendue"/> : jeton de concurrence, 409).
    /// </summary>
    Task<ResultatTemplate> EnregistrerAsync(ContexteEcriture c, string nom, string cheminSortie, string contenu, uint versionAttendue, CancellationToken ct = default);

    /// <summary>Supprime la surcharge du projet (retour au template global ou embarqué) ; 404 s'il n'y en a pas.</summary>
    Task RestaurerAsync(ContexteEcriture c, string nom, CancellationToken ct = default);
}
