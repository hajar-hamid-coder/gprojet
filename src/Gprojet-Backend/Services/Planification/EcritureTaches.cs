using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Projets;
using Gprojet.Backend.Services.Projets;

namespace Gprojet.Backend.Services.Planification;

/// <summary>Droit d'écrire les tâches d'un projet (et leurs dépendances) : celui du suivi de projet.</summary>
internal static class EcritureTaches
{
    /// <summary>422 si le projet est clos ou archivé, 403 si l'acteur n'est pas habilité.</summary>
    public static async Task ExigerEcritureTachesAsync(this ISuiviProjetService suivi, Projet projet, Guid acteurId, DateOnly jour, CancellationToken ct)
    {
        if (!await suivi.PeutEcrireAsync(projet, acteurId, jour, ct))
        {
            throw projet.Statut is StatutProjet.Cloture or StatutProjet.Archive
                ? new RegleMetierException("Un projet clôturé ou archivé est en lecture seule.")
                : new AccesRefuseException("Seuls le chef de l'entité détentrice (et ses délégataires), le chef de projet et les membres de l'équipe modifient les tâches.");
        }
    }
}
