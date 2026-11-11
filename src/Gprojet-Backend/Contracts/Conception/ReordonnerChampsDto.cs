namespace Gprojet.Backend.Contracts.Conception;

/// <summary>Nouvel ordre des champs : tous les champs de l'écran, une fois chacun.</summary>
public sealed record ReordonnerChampsDto(IReadOnlyList<Guid> ChampIds);
