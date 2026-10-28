using Gprojet.Backend.Entities.Planification;

namespace Gprojet.Backend.Repositories.Planification;

/// <summary>Repository de l'agrégat Phase (phase et livrables). Le périmètre du projet est contrôlé en amont.</summary>
public interface IPhaseRepository
{
    /// <summary>Phases du projet avec leurs livrables, par ordre (lecture seule).</summary>
    Task<IReadOnlyList<Phase>> ListerAsync(Guid projetId, CancellationToken ct = default);

    /// <summary>Phases du projet suivies par le contexte, par ordre : sert à renuméroter.</summary>
    Task<List<Phase>> ListerSuiviesAsync(Guid projetId, CancellationToken ct = default);

    /// <summary>Phase du projet avec ses livrables (suivie), ou null.</summary>
    Task<Phase?> ObtenirAsync(Guid projetId, Guid phaseId, CancellationToken ct = default);

    Task<bool> ATachesAsync(Guid phaseId, CancellationToken ct = default);

    void Ajouter(Phase phase);

    void Supprimer(Phase phase);

    void AjouterLivrable(Livrable livrable);

    void SupprimerLivrable(Livrable livrable);

    /// <summary>Tours de validation de la phase (suivis), par tour puis niveau.</summary>
    Task<List<ValidationPhase>> ListerValidationsAsync(Guid phaseId, CancellationToken ct = default);

    void AjouterValidation(ValidationPhase validation);

    /// <summary>Paramètre <c>phase.validation_chef_division</c> : ajoute le chef de division après le chef de service (faux si absent).</summary>
    Task<bool> ValidationDivisionActiveAsync(CancellationToken ct = default);

    void AppliquerVersionAttendue(Phase phase, uint version);

    void AppliquerVersionAttendue(Livrable livrable, uint version);
}
