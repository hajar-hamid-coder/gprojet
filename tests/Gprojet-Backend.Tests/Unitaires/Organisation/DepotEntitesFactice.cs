using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Organisation;
using Gprojet.Backend.Repositories.Organisation;

namespace Gprojet.Backend.Tests.Unitaires.Organisation;

/// <summary>Repository en mémoire pour les tests unitaires de services ; chaque test surcharge ce dont il a besoin.</summary>
public class DepotEntitesFactice : IEntiteOrganisationnelleRepository
{
    public List<EntiteOrganisationnelle> Entites { get; } = [];

    public List<Agent> Agents { get; } = [];

    public List<(string Ancien, string Nouveau)> Deplacements { get; } = [];

    public virtual Task<EntiteOrganisationnelle?> ObtenirDirigeeAsync(Guid agentId, CancellationToken ct = default) =>
        Task.FromResult(Entites.FirstOrDefault(e => e.ResponsableId == agentId && e.Actif));

    public virtual Task<IReadOnlyList<EntiteOrganisationnelle>> ListerAvecResponsableAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<EntiteOrganisationnelle>>([]);

    public virtual Task<IReadOnlyList<EntiteOrganisationnelle>> ListerDelegueesAsync(Guid delegataireId, DateOnly jour, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<EntiteOrganisationnelle>>([]);

    public Task<EntiteOrganisationnelle?> GetByIdAsync(Guid id, CancellationToken ct = default) => Task.FromResult(Entites.FirstOrDefault(e => e.Id == id));

    public Task<IReadOnlyList<EntiteOrganisationnelle>> ListerAsync(Perimetre perimetre, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<EntiteOrganisationnelle>>([.. Entites.Where(e => perimetre.Contient(e.Chemin))]);

    public Task<IReadOnlyList<EntiteResume>> ListerResumesAsync(Perimetre perimetre, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<EntiteResume>>([.. Entites.Where(e => perimetre.Contient(e.Chemin)).Select(Resume)]);

    public Task<EntiteResume?> ObtenirResumeAsync(Guid id, CancellationToken ct = default) =>
        Task.FromResult(Entites.Where(e => e.Id == id).Select(Resume).Cast<EntiteResume?>().FirstOrDefault());

    private EntiteResume Resume(EntiteOrganisationnelle e) =>
        new(e, Agents.FirstOrDefault(a => a.Id == e.ResponsableId) is { } r ? r.Prenom + " " + r.Nom : null, Agents.Count(a => a.EntiteId == e.Id && a.Actif));

    public Task<bool> CodeExisteAsync(string code, CancellationToken ct = default) => Task.FromResult(Entites.Any(e => e.Code == code));

    public Task<bool> ASousEntiteActiveAsync(Guid entiteId, CancellationToken ct = default) =>
        Task.FromResult(Entites.Any(e => e.ParentId == entiteId && e.Actif));

    public Task<bool> AAgentActifAsync(Guid entiteId, CancellationToken ct = default) =>
        Task.FromResult(Agents.Any(a => a.EntiteId == entiteId && a.Actif));

    public Task<Agent?> ObtenirAgentActifAsync(Guid agentId, CancellationToken ct = default) =>
        Task.FromResult(Agents.FirstOrDefault(a => a.Id == agentId && a.Actif));

    public void Ajouter(EntiteOrganisationnelle entite) => Entites.Add(entite);

    public void AppliquerVersionAttendue(EntiteOrganisationnelle entite, uint version)
    {
    }

    public Task DeplacerSousArbreAsync(Guid entiteId, string ancienChemin, string nouveauChemin, Guid modifiePar, CancellationToken ct = default)
    {
        Deplacements.Add((ancienChemin, nouveauChemin));
        return Task.CompletedTask;
    }
}
