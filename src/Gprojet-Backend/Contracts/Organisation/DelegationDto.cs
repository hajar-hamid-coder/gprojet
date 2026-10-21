namespace Gprojet.Backend.Contracts.Organisation;

/// <param name="Version">Jeton de concurrence (xmin).</param>
public sealed record DelegationDto(
    Guid Id,
    Guid DelegantId,
    string DelegantNom,
    Guid DelegataireId,
    string DelegataireNom,
    Guid EntiteId,
    string EntiteLibelle,
    DateOnly DateDebut,
    DateOnly DateFin,
    string? Motif,
    bool PeutCreerProjet,
    bool PeutAffecter,
    bool PeutValider,
    uint Version);
