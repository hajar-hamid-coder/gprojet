namespace Gprojet.Backend.Contracts.Organisation;

/// <summary>Le délégant est l'utilisateur courant, qui doit être le responsable de l'entité.</summary>
public sealed record CreerDelegationDto(
    Guid DelegataireId,
    Guid EntiteId,
    DateOnly DateDebut,
    DateOnly DateFin,
    string? Motif,
    bool PeutCreerProjet,
    bool PeutAffecter,
    bool PeutValider);
