using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Organisation;

namespace Gprojet.Backend.Repositories.Organisation;

/// <summary>Repository de l'agrégat Entité organisationnelle (organigramme et délégations qui portent sur une entité).</summary>
public interface IEntiteOrganisationnelleRepository
{
    /// <summary>Entité active dirigée par l'agent (au plus une : <c>ux_entite_responsable</c>), sinon null.</summary>
    Task<EntiteOrganisationnelle?> ObtenirDirigeeAsync(Guid agentId, CancellationToken ct = default);

    /// <summary>
    /// Entités actives confiées à l'agent par une délégation non révoquée couvrant <paramref name="jour"/>,
    /// dont le délégant est toujours le responsable.
    /// </summary>
    Task<IReadOnlyList<EntiteOrganisationnelle>> ListerDelegueesAsync(Guid delegataireId, DateOnly jour, CancellationToken ct = default);

    /// <summary>Entités actives qui ont un responsable actif (avec son <c>Responsable</c> chargé), sans suivi : les chefs destinataires des rapports planifiés.</summary>
    Task<IReadOnlyList<EntiteOrganisationnelle>> ListerAvecResponsableAsync(CancellationToken ct = default);

    /// <summary>Entité suivie par le contexte (modifiable), sinon null.</summary>
    Task<EntiteOrganisationnelle?> GetByIdAsync(Guid id, CancellationToken ct = default);

    /// <summary>Entités du périmètre, dans l'ordre des chemins (parents avant enfants).</summary>
    Task<IReadOnlyList<EntiteOrganisationnelle>> ListerAsync(Perimetre perimetre, CancellationToken ct = default);

    /// <summary>Comme <see cref="ListerAsync"/>, avec nom du responsable et effectif calculés dans la même requête (sans N+1).</summary>
    Task<IReadOnlyList<EntiteResume>> ListerResumesAsync(Perimetre perimetre, CancellationToken ct = default);

    /// <summary>Une entité avec nom du responsable et effectif (lecture seule, valeurs lues en base), sinon null.</summary>
    Task<EntiteResume?> ObtenirResumeAsync(Guid id, CancellationToken ct = default);

    Task<bool> CodeExisteAsync(string code, CancellationToken ct = default);

    /// <summary>Vrai si l'entité a au moins une sous-entité active.</summary>
    Task<bool> ASousEntiteActiveAsync(Guid entiteId, CancellationToken ct = default);

    /// <summary>Vrai si au moins un agent actif est rattaché à l'entité.</summary>
    Task<bool> AAgentActifAsync(Guid entiteId, CancellationToken ct = default);

    /// <summary>Agent actif avec son entité de rattachement, sinon null.</summary>
    Task<Agent?> ObtenirAgentActifAsync(Guid agentId, CancellationToken ct = default);

    void Ajouter(EntiteOrganisationnelle entite);

    /// <summary>Fixe le jeton de concurrence (xmin) lu par le client : le prochain enregistrement échoue si la ligne a changé.</summary>
    void AppliquerVersionAttendue(EntiteOrganisationnelle entite, uint version);

    /// <summary>
    /// Une seule requête : recalcule le chemin des entités descendantes (l'entité elle-même est modifiée par EF)
    /// et le <c>chemin_entite</c> des projets portés par l'entité ou ses descendantes. À appeler dans la transaction du cas d'usage.
    /// </summary>
    Task DeplacerSousArbreAsync(Guid entiteId, string ancienChemin, string nouveauChemin, Guid modifiePar, CancellationToken ct = default);
}
