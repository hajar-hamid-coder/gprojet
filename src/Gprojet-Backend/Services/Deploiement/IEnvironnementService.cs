using Gprojet.Backend.Entities.Deploiement;
using Gprojet.Backend.Entities.Projets;

namespace Gprojet.Backend.Services.Deploiement;

/// <summary>
/// Environnements d'un projet (dev, recette, préprod, prod). Le projet doit avoir été chargé avec son équipe (<c>ObtenirPourSuiviAsync</c>) ;
/// aucun enregistrement ici. Écriture : mêmes habilitations que le suivi du projet (403 sinon, 422 si projet clos ou archivé) ;
/// responsable hors équipe : 422 ; type déjà présent : 409.
/// </summary>
public interface IEnvironnementService
{
    Task CreerAsync(Projet projet, Environnement saisie, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    /// <summary>Applique type, nom, URL, serveurs et responsable de <paramref name="saisie"/> à <paramref name="existant"/>.</summary>
    Task ModifierAsync(Projet projet, Environnement existant, Environnement saisie, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    Task SupprimerAsync(Projet projet, Environnement environnement, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    /// <summary>Droit de lancer une sonde immédiate : même habilitation que l'écriture (403 pour un observateur, 422 si projet clos ou archivé).</summary>
    Task ExigerDroitSondeAsync(Projet projet, Guid acteurId, DateOnly jour, CancellationToken ct = default);
}
