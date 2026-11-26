using Gprojet.Backend.Entities.Planification;
using Gprojet.Backend.Entities.Projets;
using Gprojet.Backend.Entities.Securite;

namespace Gprojet.Backend.Services.Securite;

/// <summary>
/// Gestion des vulnérabilités : import d'un rapport GitLab (SAST, DAST, dépendances, conteneurs) en tickets VULNERABILITE dans <c>tache</c>, avec CVSS 3.1 et échéance de correction (SLA par criticité).
/// Dédoublonnage par empreinte (projet, source, identifiant, emplacement) : un constat déjà connu n'est pas recréé. Écriture : droit d'écriture du projet (403, 422 si clos) ; JSON invalide : 400.
/// </summary>
public interface IVulnerabiliteService
{
    /// <summary>Renvoie (créées, doublons ignorés).</summary>
    Task<(int Creees, int Doublons)> ImporterAsync(Projet projet, Tache tache, SourceVulnerabilite source, string rapport, Guid acteurId, DateOnly jour, DateTimeOffset maintenant, CancellationToken ct = default);
}
