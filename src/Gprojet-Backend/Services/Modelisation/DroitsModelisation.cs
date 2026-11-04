using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Modelisation;
using Gprojet.Backend.Entities.Projets;
using Gprojet.Backend.Services.Projets;

namespace Gprojet.Backend.Services.Modelisation;

/// <summary>Droit d'écrire un modèle : celui du suivi du projet ; seul un modèle en brouillon est modifiable.</summary>
internal static class DroitsModelisation
{
    /// <summary>403 si l'acteur n'est pas habilité, 422 si le projet est clos / archivé ou le modèle n'est plus un brouillon.</summary>
    public static async Task ExigerEcritureAsync(this ISuiviProjetService suivi, ContexteEcriture c, CancellationToken ct)
    {
        await ExigerSuiviAsync(suivi, c, ct);
        if (c.Modele is { Statut: not StatutModeleDomaine.Brouillon })
        {
            throw new RegleMetierException("Seul un modèle en brouillon est modifiable.");
        }
    }

    /// <summary>
    /// Mise en page d'un diagramme (vue, sans effet sur la sémantique) : mêmes 403 / 422 de projet, mais seul un modèle figé la refuse (422).
    /// </summary>
    public static async Task ExigerEcritureVueAsync(this ISuiviProjetService suivi, ContexteEcriture c, CancellationToken ct)
    {
        await ExigerSuiviAsync(suivi, c, ct);
        if (c.Modele is { Statut: StatutModeleDomaine.Fige })
        {
            throw new RegleMetierException("Un modèle figé est en lecture seule.");
        }
    }

    /// <summary>Génération du code d'un modèle (qui ne le modifie pas, quel que soit son statut) : mêmes 403 / 422 de projet que l'écriture.</summary>
    public static Task ExigerGenerationAsync(this ISuiviProjetService suivi, ContexteEcriture c, CancellationToken ct) => ExigerSuiviAsync(suivi, c, ct);

    private static async Task ExigerSuiviAsync(ISuiviProjetService suivi, ContexteEcriture c, CancellationToken ct)
    {
        if (!await suivi.PeutEcrireAsync(c.Projet, c.ActeurId, c.Jour, ct))
        {
            throw c.Projet.Statut is StatutProjet.Cloture or StatutProjet.Archive
                ? new RegleMetierException("Un projet clôturé ou archivé est en lecture seule.")
                : new AccesRefuseException("Seuls le chef de l'entité détentrice (et ses délégataires), le chef de projet et les membres de l'équipe modifient les modèles.");
        }
    }
}
