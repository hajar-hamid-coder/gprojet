namespace Gprojet.Backend.Contracts.Planification;

/// <summary>Les statuts de départ et d'arrivée ne sont lus qu'à la création ; <paramref name="Version"/> qu'en modification.</summary>
public sealed record SaisieTransitionDto(Guid StatutDepuisId, Guid StatutVersId, string? Libelle, IReadOnlyList<string> RolesAutorises, uint Version);
