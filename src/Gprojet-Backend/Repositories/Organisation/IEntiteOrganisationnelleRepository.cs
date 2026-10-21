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
}
