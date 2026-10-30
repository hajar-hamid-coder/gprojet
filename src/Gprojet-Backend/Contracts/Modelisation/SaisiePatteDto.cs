namespace Gprojet.Backend.Contracts.Modelisation;

/// <summary>Patte d'une association. Le rôle (snake_case) est obligatoire sur chaque patte d'une association réflexive (R7).</summary>
public sealed record SaisiePatteDto(
    Guid EntiteId,
    short CardMin,
    CardinaliteMaxDto CardMax,
    string? Role = null,
    string? NomNavigation = null,
    bool EstNavigable = true,
    short Ordre = 1,
    uint Version = 0);
