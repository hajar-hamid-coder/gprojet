namespace Gprojet.Backend.Contracts.Modelisation;

public sealed record PatteDto(
    Guid Id,
    Guid AssociationId,
    Guid EntiteId,
    short CardMin,
    CardinaliteMaxDto CardMax,
    string? Role,
    string? NomNavigation,
    bool EstNavigable,
    short Ordre,
    uint Version);
