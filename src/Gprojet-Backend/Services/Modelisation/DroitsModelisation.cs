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
        if (!await suivi.PeutEcrireAsync(c.Projet, c.ActeurId, c.Jour, ct))
        {
            throw c.Projet.Statut is StatutProjet.Cloture or StatutProjet.Archive
                ? new RegleMetierException("Un projet clôturé ou archivé est en lecture seule.")
                : new AccesRefuseException("Seuls le chef de l'entité détentrice (et ses délégataires), le chef de projet et les membres de l'équipe modifient les modèles.");
        }

        if (c.Modele is { Statut: not StatutModeleDomaine.Brouillon })
        {
            throw new RegleMetierException("Seul un modèle en brouillon est modifiable.");
        }
    }
}
