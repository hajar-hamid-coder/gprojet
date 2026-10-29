namespace Gprojet.Backend.Contracts.Planification;

/// <summary>Transition de ticket que l'utilisateur courant peut effectuer dans ce projet (rôle de projet pris en compte). <see cref="Id"/> = transition du workflow.</summary>
public sealed record TransitionAutoriseeDto(Guid Id, Guid ProjetId, Guid StatutDepuisId, Guid StatutVersId, string? Libelle);
