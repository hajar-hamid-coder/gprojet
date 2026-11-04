using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Modelisation;
using Gprojet.Backend.Services.Modelisation;

namespace Gprojet.Backend.Services.Generation;

/// <summary>Régénération incrémentale du code d'un modèle dans son dossier cible (<see cref="Regenerateur"/>).</summary>
public interface IRegenerationService
{
    /// <summary>Plan et diffs, sans rien écrire ; génération en erreur : rapport d'échec, plan vide.</summary>
    Task<PrevisualisationRegeneration> PrevisualiserAsync(ModeleDomaine complet, IDossierCible dossier, CancellationToken ct = default);

    /// <summary>
    /// Droit du suivi du projet (403 / 422), génération, application (conflits et suppressions écrits seulement si leur chemin est dans
    /// <paramref name="confirmes"/>) et ajout de l'exécution (ECHEC si erreur de génération ou écriture refusée, sinon SUCCES ; rapport JSON) à valider par l'appelant.
    /// </summary>
    Task<RapportRegeneration> AppliquerAsync(
        ContexteEcriture c, ModeleDomaine complet, IDossierCible dossier, IReadOnlySet<string> confirmes, CancellationToken ct = default);
}
