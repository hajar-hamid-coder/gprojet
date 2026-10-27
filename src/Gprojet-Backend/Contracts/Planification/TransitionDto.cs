namespace Gprojet.Backend.Contracts.Planification;

/// <summary><paramref name="RolesAutorises"/> : valeurs SQL de RoleProjet (CHEF_PROJET, MEMBRE, OBSERVATEUR) ; vide = tous.</summary>
public sealed record TransitionDto(
    Guid Id, Guid WorkflowId, Guid StatutDepuisId, Guid StatutVersId, string? Libelle, IReadOnlyList<string> RolesAutorises, uint Version);
