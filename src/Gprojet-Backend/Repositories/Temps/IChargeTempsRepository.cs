using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Temps;

namespace Gprojet.Backend.Repositories.Temps;

/// <summary>
/// Lecture de reporting de la charge (projections, sans mapping) et trace des alertes de charge. Le périmètre du projet est contrôlé
/// en amont ; le job d'alerte lit hors périmètre utilisateur (aucun utilisateur courant).
/// </summary>
public interface IChargeTempsRepository
{
    /// <summary>
    /// Phases et tâches du projet avec les heures consommées, qui sont celles des saisies de feuilles VALIDEE ou VERROUILLEE
    /// (BROUILLON, SOUMISE et REJETEE ne comptent pas) ; null si le projet n'existe pas.
    /// </summary>
    Task<ChargeProjet?> ObtenirChargeAsync(Guid projetId, CancellationToken ct = default);

    /// <summary>Paramètre <c>alerte.seuil_charge_consommee_pct</c> ; 80 s'il est absent ou non positif.</summary>
    Task<decimal> ObtenirSeuilChargeConsommeePctAsync(CancellationToken ct = default);

    /// <summary>Projets EN_COURS (non supprimés), par code.</summary>
    Task<IReadOnlyList<ProjetEnCours>> ListerProjetsEnCoursAsync(CancellationToken ct = default);

    /// <summary>Alertes émises du projet et encore actives (suivies).</summary>
    Task<List<AlerteCharge>> ListerAlertesAsync(Guid projetId, CancellationToken ct = default);

    void AjouterAlerte(AlerteCharge alerte);

    void SupprimerAlerte(AlerteCharge alerte);
}
