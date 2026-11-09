using Gprojet.Backend.Entities.Projets;

namespace Gprojet.Backend.Services.Projets;

/// <summary>
/// Jalons et registre RAID d'un projet (H-078). Le projet doit avoir été chargé avec son équipe et ses entités
/// (<c>ObtenirPourSuiviAsync</c>) ; aucun enregistrement ici. Écriture : chef (ou délégataire du droit d'affecter) de l'entité
/// détentrice (porteuse, sinon créatrice), chef de projet, membres non observateurs (403 sinon) ; projet clos ou archivé,
/// phase d'un autre projet, responsable non admissible : 422.
/// </summary>
public interface ISuiviProjetService
{
    /// <summary>Statut d'un jalon à la date <paramref name="jour"/> : ANNULE et ATTEINT sont saisis, EN_RETARD se déduit de la date prévue.</summary>
    StatutJalon StatutCalcule(Jalon jalon, DateOnly jour);

    /// <summary>Ajoute le jalon <paramref name="saisie"/> (statut recalculé) au projet.</summary>
    Task CreerJalonAsync(Projet projet, Jalon saisie, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    /// <summary>Applique libellé, dates, phase et statut (recalculé) de <paramref name="saisie"/> à <paramref name="existant"/>.</summary>
    Task ModifierJalonAsync(Projet projet, Jalon existant, Jalon saisie, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    Task SupprimerJalonAsync(Projet projet, Jalon jalon, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    Task CreerRaidAsync(Projet projet, ElementRaid saisie, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    /// <summary>Applique les champs saisis de <paramref name="saisie"/> à <paramref name="existant"/> (la criticité reste calculée par la base).</summary>
    Task ModifierRaidAsync(Projet projet, ElementRaid existant, ElementRaid saisie, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    /// <summary>Même règle que l'écriture (habilitation et statut), sans lever d'exception : sert aux indicateurs de la fiche projet.</summary>
    Task<bool> PeutEcrireAsync(Projet projet, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    /// <summary>Lève 403 si l'acteur n'est pas habilité à écrire dans le projet, 422 si le projet est clos ou archivé.</summary>
    Task ExigerEcritureAsync(Projet projet, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    /// <summary>Lève 422 si le responsable n'est pas un agent actif de l'équipe ni le chef de l'entité détentrice (null accepté).</summary>
    Task ExigerResponsableAdmissibleAsync(Projet projet, Guid? responsableId, DateOnly jour, CancellationToken ct = default);

    Task SupprimerRaidAsync(Projet projet, ElementRaid element, Guid acteurId, DateOnly jour, CancellationToken ct = default);
}
