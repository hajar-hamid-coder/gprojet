namespace Gprojet.Backend.Contracts.Modelisation;

/// <summary>Patte d'association du format d'échange : entité référencée par module + nom technique.</summary>
public sealed record PatteEchangeDto(
    ReferenceElementDto Entite,
    short CardMin,
    CardinaliteMaxDto CardMax,
    bool EstNavigable,
    short Ordre,
    string? Role = null,
    string? NomNavigation = null);
